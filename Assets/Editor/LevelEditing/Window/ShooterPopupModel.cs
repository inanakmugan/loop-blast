using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// State of the queue's add/edit popup: which palette color is selected and
    /// which ammo is preselected. Choosing an ammo with a color selected yields
    /// the Shooter to write; without a color nothing happens. Pure.
    /// </summary>
    public sealed class ShooterPopupModel
    {
        /// <summary>Number of ammo buttons; the values are 1..this times <see cref="LevelValidator.AmmoUnit"/> (10..50).</summary>
        public const int AmmoChoiceCount = 5;

        /// <summary>The ammo button values, smallest first: multiples of the ammo unit (I1a).</summary>
        public static IReadOnlyList<int> AmmoChoices { get; } = CreateAmmoChoices();

        /// <summary>Selected palette index, or -1 when the palette is empty.</summary>
        public int Color { get; private set; }

        /// <summary>The preselected ammo, always one of <see cref="AmmoChoices"/>.</summary>
        public int Ammo { get; private set; }

        /// <summary>Palette size the popup was opened with.</summary>
        public int PaletteCount { get; }

        /// <summary>True when the popup shows the Locked toggle (editing an existing Shooter).</summary>
        public bool HasLockToggle { get; }

        /// <summary>The Locked toggle's value; false when there is no toggle.</summary>
        public bool IsLocked { get; private set; }

        /// <summary>
        /// Opens on <paramref name="color"/> (clamped into the palette, -1 when it is
        /// empty) and <paramref name="ammo"/> (the first choice when it is not one of
        /// them). With <paramref name="isLocked"/> set the popup shows a Locked
        /// toggle starting at that value; null shows none (adding a Shooter).
        /// </summary>
        public ShooterPopupModel(int paletteCount, int color, int ammo, bool? isLocked = null)
        {
            HasLockToggle = isLocked.HasValue;
            IsLocked = isLocked ?? false;
            if (paletteCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(paletteCount), paletteCount, "Palette count must not be negative.");
            }

            PaletteCount = paletteCount;
            Color = paletteCount == 0 ? -1 : Math.Max(0, Math.Min(paletteCount - 1, color));
            Ammo = IsChoice(ammo) ? ammo : AmmoChoices[0];
        }

        /// <summary>Selects palette entry <paramref name="color"/>; out-of-range values are ignored.</summary>
        public void SelectColor(int color)
        {
            if (color >= 0 && color < PaletteCount)
            {
                Color = color;
            }
        }

        /// <summary>Sets the Locked toggle; ignored when the popup has none.</summary>
        public void SetLocked(bool isLocked)
        {
            if (HasLockToggle)
            {
                IsLocked = isLocked;
            }
        }

        /// <summary>
        /// The ammo button <paramref name="ammo"/> was clicked: true with the
        /// selected color and that ammo when a color is selected and the ammo is
        /// one of the choices.
        /// </summary>
        public bool TryChoose(int ammo, out int color, out int chosenAmmo)
        {
            color = Color;
            chosenAmmo = ammo;
            if (Color < 0 || !IsChoice(ammo))
            {
                return false;
            }

            Ammo = ammo;
            return true;
        }

        private static bool IsChoice(int ammo)
        {
            foreach (var choice in AmmoChoices)
            {
                if (choice == ammo)
                {
                    return true;
                }
            }

            return false;
        }

        private static IReadOnlyList<int> CreateAmmoChoices()
        {
            var choices = new int[AmmoChoiceCount];
            for (var i = 0; i < choices.Length; i++)
            {
                choices[i] = (i + 1) * LevelValidator.AmmoUnit;
            }

            return Array.AsReadOnly(choices);
        }
    }
}
