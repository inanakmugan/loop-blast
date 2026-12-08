using System;
using System.Collections.Generic;

namespace LoopBlast.UI
{
    /// <summary>Every screen and dialog of the menus (Module 31; later modules add theirs).</summary>
    public enum ScreenId
    {
        /// <summary>No screen yet.</summary>
        None = 0,

        /// <summary>The map: top bar, level path, Play (full screen).</summary>
        Map = 1,

        /// <summary>The Heart refill dialog.</summary>
        HeartRefill = 2,

        /// <summary>The development panel of the map (development builds only).</summary>
        DevPanel = 3,

        /// <summary>The settings panel of the map (Module 32).</summary>
        Settings = 4,

        /// <summary>The Credits page over Settings.</summary>
        Credits = 5,

        /// <summary>The demo coin shop (map only, D66).</summary>
        Shop = 6,

        /// <summary>The coin-pack card ("Not enough coins", D25).</summary>
        CoinPackCard = 7,

        /// <summary>A one-line notice (a level that could not be loaded).</summary>
        Notice = 8,

        /// <summary>A running level: the full screen of the Game scene's dialog stack.</summary>
        Level = 9,

        /// <summary>The pause panel of a level.</summary>
        Pause = 10,

        /// <summary>The Booster purchase dialog of a level.</summary>
        BoosterPurchase = 11,

        /// <summary>The win screen of a level (Module 33): coins, x2, Continue.</summary>
        WinResult = 12,

        /// <summary>The continue offer after "Out of space" or "Locked" (Module 33).</summary>
        ContinueOffer = 13,

        /// <summary>The single loss warning (Module 33), over the continue offer or the pause panel.</summary>
        LossWarning = 14,

        /// <summary>The Defeated card after a loss is accepted (Module 33).</summary>
        Defeated = 15,

        /// <summary>A New Feature card at the start of a level (Module 35).</summary>
        FeatureCard = 16,

        /// <summary>A booster intro card at the booster's unlock level (Module 35).</summary>
        BoosterCard = 17,

        /// <summary>The leaderboard tab (Module 36, full screen). The Shop tab is <see cref="Shop"/> as a full screen.</summary>
        Leaderboard = 18,

        /// <summary>The daily rewards calendar over the map (Module 36).</summary>
        DailyRewards = 19,

        /// <summary>An intro card on the map for a meta screen or event (Module 36).</summary>
        MapCard = 20,

        /// <summary>The Win Streak screen over the Map tab (Module 37).</summary>
        WinStreak = 21,

        /// <summary>The Pixel Pass screen over the Map tab (Module 37).</summary>
        PixelPass = 22,

        /// <summary>The "Pass unlocked" rewards dialog over the Pixel Pass screen (Module 37).</summary>
        EventRewards = 23,

        /// <summary>The Profile dialog over the Map or Leaderboard tab (Module 47).</summary>
        Profile = 24,

        /// <summary>The "Your name" dialog over the Profile dialog (Module 47 third follow-up).</summary>
        NameEdit = 25,

        /// <summary>The Level Select dialog over the map's settings panel (Module 50).</summary>
        LevelSelect = 26,

        /// <summary>The free play win card of a level (Module 50): Next level, Level Select.</summary>
        FreePlayWin = 27,

        /// <summary>The free play loss card of a level (Module 50): Try again, Level Select.</summary>
        FreePlayLoss = 28
    }

    /// <summary>
    /// The navigation state of the menus: one full screen, with dialogs stacked
    /// on top of it. Showing a full screen replaces the current one and closes
    /// every dialog; a dialog opens on top; the back action closes the top
    /// dialog. Only the top entry takes input, so a view asks
    /// <see cref="AcceptsInput"/> before it reacts to a tap. Plain C#; the views
    /// draw the backdrop and the motion.
    /// </summary>
    public sealed class ScreenStack
    {
        private readonly List<ScreenId> dialogs = new List<ScreenId>();

        /// <summary>The full screen under the dialogs.</summary>
        public ScreenId FullScreen { get; private set; }

        /// <summary>Open dialogs, bottom first.</summary>
        public IReadOnlyList<ScreenId> Dialogs => dialogs;

        /// <summary>The entry that takes input: the top dialog, else the full screen.</summary>
        public ScreenId Top => dialogs.Count > 0 ? dialogs[dialogs.Count - 1] : FullScreen;

        /// <summary>
        /// The entry under the top dialog (Module 41 follow-up: a dialog under another is hidden, not covered): the
        /// dialog below it, or the full screen under a single dialog; <see cref="ScreenId.None"/> when no dialog is open.
        /// </summary>
        public ScreenId Below => dialogs.Count == 0 ? ScreenId.None : dialogs.Count > 1 ? dialogs[dialogs.Count - 2] : FullScreen;

        /// <summary>Whether any dialog is open (the dim backdrop shows).</summary>
        public bool IsDialogOpen => dialogs.Count > 0;

        /// <summary>Counts every change, so a view can redraw only when it moved (no event to unsubscribe).</summary>
        public int Revision { get; private set; }

        /// <summary>Shows <paramref name="screen"/> as the full screen and closes every dialog.</summary>
        public void ShowFull(ScreenId screen)
        {
            if (screen == ScreenId.None)
            {
                throw new ArgumentException("A full screen must be a screen.", nameof(screen));
            }

            FullScreen = screen;
            dialogs.Clear();
            Revision++;
        }

        /// <summary>Opens <paramref name="dialog"/> on top; false (and no change) when it is already open or no full screen shows.</summary>
        public bool Push(ScreenId dialog)
        {
            if (dialog == ScreenId.None || FullScreen == ScreenId.None || dialog == FullScreen || dialogs.Contains(dialog))
            {
                return false;
            }

            dialogs.Add(dialog);
            Revision++;
            return true;
        }

        /// <summary>The back action: closes the top dialog. False when only the full screen shows.</summary>
        public bool Back()
        {
            if (dialogs.Count == 0)
            {
                return false;
            }

            dialogs.RemoveAt(dialogs.Count - 1);
            Revision++;
            return true;
        }

        /// <summary>Closes <paramref name="dialog"/> when it is the top entry; false otherwise.</summary>
        public bool Close(ScreenId dialog) => dialogs.Count > 0 && Top == dialog && Back();

        /// <summary>Whether <paramref name="screen"/> is the full screen or an open dialog.</summary>
        public bool IsOpen(ScreenId screen) => screen != ScreenId.None && (FullScreen == screen || dialogs.Contains(screen));

        /// <summary>Whether <paramref name="screen"/> takes input now: only the top entry does.</summary>
        public bool AcceptsInput(ScreenId screen) => screen != ScreenId.None && Top == screen;
    }
}
