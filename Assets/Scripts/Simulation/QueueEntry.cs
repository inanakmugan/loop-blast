using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// One Queue cell during play: a Shooter waiting in the Queue, or a Shooter
    /// Tube (MECHANICS 5.4, D41, D45) that shows one Shooter and holds the rest.
    /// Entries keep their identity while the Queue changes around them (launch,
    /// Hand pick, Shuffle, an entry at 0 Ammo vanishing at the front, the next
    /// Shooter coming out of a Tube), so the view keys its Queue Bots by
    /// <see cref="Id"/>. Read-only outside the simulation;
    /// <see cref="QueueState"/> keeps the position current.
    /// </summary>
    public sealed class QueueEntry
    {
        private readonly List<ShooterDef> insideShooters = new List<ShooterDef>();
        private readonly List<int> insideAmmo = new List<int>();

        /// <summary>Index of the entry's starting cell in the layout's Cells (sorted by column, then row); stable for the level.</summary>
        public int Id { get; }

        /// <summary>
        /// Color, starting Ammo, the Hidden flag and the starting lock flag from
        /// the level; <see cref="Ammo"/> and <see cref="IsLocked"/> are the current
        /// ones. For a Tube, the Shooter shown now: it changes each time the next
        /// one comes out.
        /// </summary>
        public ShooterDef Shooter { get; private set; }

        /// <summary>
        /// Current Ammo: the starting Ammo until Super Shooter takes some (D40).
        /// An entry at 0 keeps its cell and vanishes, without a Tray, when it
        /// reaches the front row.
        /// </summary>
        public int Ammo { get; internal set; }

        /// <summary>
        /// The link group the entry launches with, or null when unlinked. Becomes
        /// null when its link is left with a single member.
        /// </summary>
        public int? LinkId { get; internal set; }

        /// <summary>
        /// True when Color and Ammo may be shown: the Shooter is not hidden, has
        /// been at the front of its column, or was picked by Hand. Never turns
        /// back to false (a revealed entry shuffled back stays revealed).
        /// </summary>
        public bool IsRevealed { get; internal set; }

        /// <summary>
        /// True while a Lock covers the entry (MECHANICS 5.3): it cannot be
        /// launched, picked or shuffled, and the view hides its Color and Ammo.
        /// Stays true while a Key flies to it; turns false on LockOpened and
        /// never back.
        /// </summary>
        public bool IsLocked { get; internal set; }

        /// <summary>Current Queue column.</summary>
        public int Column { get; internal set; }

        /// <summary>Current row in the column; 0 is the front.</summary>
        public int Row { get; internal set; }

        /// <summary>
        /// Shooters still inside the Tube behind the shown one, the number the
        /// view shows below it (D41); 0 for an ordinary entry, and for a Tube
        /// once its last Shooter came out. Members Super Shooter left at 0 count
        /// until their turn comes, when they are skipped (D45).
        /// </summary>
        public int InsideCount => insideShooters.Count;

        /// <summary>True while the entry is a Tube with Shooters still inside it.</summary>
        public bool IsTube => insideShooters.Count > 0;

        /// <summary>
        /// True for a Hammer (D56): not a Shooter, with no Color and no Ammo. It
        /// leaves the Queue by itself on the tick it is at the front of its
        /// column, or when Hand picks it; it is never launched, shuffled or
        /// counted for the Finale.
        /// </summary>
        public bool IsHammer => Shooter.IsHammer;

        internal QueueEntry(int id, QueueCell cell)
        {
            Id = id;
            Shooter = cell.Shooter;
            Ammo = cell.Shooter.Ammo;
            LinkId = cell.LinkId;
            IsRevealed = !cell.Shooter.Hidden;
            IsLocked = cell.Shooter.IsLocked;
            Column = cell.Column;
            Row = cell.Row;
            var tube = cell.TubeContents;
            for (var k = 1; k < tube.Count; k++)
            {
                insideShooters.Add(tube[k]);
                insideAmmo.Add(tube[k].Ammo);
            }
        }

        /// <summary>The <paramref name="index"/>-th Shooter inside the Tube (0 comes out next); throws outside 0..InsideCount-1.</summary>
        public ShooterDef InsideShooter(int index)
        {
            RequireInside(index);
            return insideShooters[index];
        }

        /// <summary>Current Ammo of the <paramref name="index"/>-th Shooter inside the Tube; throws outside 0..InsideCount-1.</summary>
        public int InsideAmmo(int index)
        {
            RequireInside(index);
            return insideAmmo[index];
        }

        /// <summary>
        /// The entry as a QueueCell at its current position, with its current
        /// lock state and its current Ammo, for <see cref="QueueRules"/> and the
        /// stall search. A QueueCell cannot hold 0 Ammo, so an entry at 0 keeps
        /// its starting Ammo in the cell: callers that care read <see cref="Ammo"/>.
        /// Only the shown Shooter of a Tube is in the cell (it launches alone).
        /// A Hammer is a Hammer cell.
        /// </summary>
        public QueueCell ToCell()
        {
            if (IsHammer)
            {
                return new QueueCell(Column, Row, ShooterDef.Hammer(), LinkId);
            }

            var ammo = Ammo > 0 ? Ammo : Shooter.Ammo;
            return new QueueCell(Column, Row, new ShooterDef(Shooter.Color, ammo, Shooter.Hidden, IsLocked), LinkId);
        }

        // Super Shooter's deduction into a Tube (D45).
        internal void SetInsideAmmo(int index, int ammo)
        {
            RequireInside(index);
            insideAmmo[index] = ammo;
        }

        // The shown Shooter left (launch, Hand pick, or a vanish at 0): the next
        // one inside with Ammo comes out in the same cell; those at 0 before it
        // are skipped without being shown (D45). False, with nothing left inside,
        // when no Shooter with Ammo was left: the entry then leaves the Queue.
        // True when a Shooter with Ammo is still inside the Tube, so TryAdvanceTube would show it.
        internal bool HasInsideWithAmmo
        {
            get
            {
                for (var k = 0; k < insideAmmo.Count; k++)
                {
                    if (insideAmmo[k] > 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// The Colour of the shown Shooter that vanished at 0 Ammo the last time
        /// this Tube showed its next one, or null when that one left by a launch
        /// or a Hand pick (R4: TubeAdvanced carries it, so the view can flash it).
        /// </summary>
        internal ColorId? VanishedColor { get; private set; }

        // Records how the shown Shooter left, right after TryAdvanceTube succeeded.
        internal void SetTubeAdvance(ColorId? vanishedColor) => VanishedColor = vanishedColor;

        internal bool TryAdvanceTube()
        {
            while (insideShooters.Count > 0)
            {
                var next = insideShooters[0];
                var ammo = insideAmmo[0];
                insideShooters.RemoveAt(0);
                insideAmmo.RemoveAt(0);
                if (ammo > 0)
                {
                    Shooter = next;
                    Ammo = ammo;
                    return true;
                }
            }

            return false;
        }

        private void RequireInside(int index)
        {
            if (index < 0 || index >= insideShooters.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Queue entry {Id} holds {insideShooters.Count} Shooters inside.");
            }
        }
    }
}
