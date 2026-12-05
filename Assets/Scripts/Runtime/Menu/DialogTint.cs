using LoopBlast.Meta;

namespace LoopBlast.Runtime
{
    /// <summary>The parts of a dialog the tier rule decides about.</summary>
    public enum DialogElement
    {
        /// <summary>The toy panel (Module 45; the frame image before).</summary>
        Frame,

        /// <summary>The toy title plate on the panel's top edge (Module 45; the ribbon before).</summary>
        TitlePlate,

        /// <summary>The title's text on the plate.</summary>
        Title,

        /// <summary>A cream card under rows.</summary>
        Card,

        /// <summary>Body text.</summary>
        Text,

        /// <summary>A button of any kind.</summary>
        Button
    }

    /// <summary>
    /// The tier rule of every dialog of a level (Module 33 follow-up, D65, D67; Module 41 on the kit; Module 45 on the toy
    /// kit, D80): on Hard and Very Hard levels the panel and the title plate take the tier's parts, red and magenta like
    /// the map nodes; the title text stays white, and cards, text and buttons never change (the main action stays
    /// yellow). Written once here; <see cref="UiDialogFrame.SetTier"/> is how a dialog and the result overlay apply it.
    /// </summary>
    public static class DialogTint
    {
        /// <summary>Whether <paramref name="element"/> takes the tier look: the panel and the title plate only.</summary>
        public static bool TakesTierTint(DialogElement element) => element == DialogElement.Frame || element == DialogElement.TitlePlate;

        /// <summary>The tier whose look <paramref name="element"/> takes on a level of <paramref name="tier"/>; Normal for every other part.</summary>
        public static DifficultyTier TierOf(DialogElement element, DifficultyTier tier) => TakesTierTint(element) ? tier : DifficultyTier.Normal;
    }
}
