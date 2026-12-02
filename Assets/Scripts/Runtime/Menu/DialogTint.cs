using LoopBlast.Meta;

namespace LoopBlast.Runtime
{
    /// <summary>The parts of a dialog the tier rule decides about.</summary>
    public enum DialogElement
    {
        /// <summary>The frame image with its light face.</summary>
        Frame,

        /// <summary>The title ribbon.</summary>
        Ribbon,

        /// <summary>The title's text on the ribbon.</summary>
        Title,

        /// <summary>A white card under rows.</summary>
        Card,

        /// <summary>Body text.</summary>
        Text,

        /// <summary>A button of any kind.</summary>
        Button
    }

    /// <summary>
    /// The tier rule of every dialog of a level (Module 33 follow-up, D65, D67; Module 41 on the kit): on Hard and Very
    /// Hard levels the frame and the ribbon take the tier's images, red and magenta like the map nodes (D74); the face
    /// in the frame, cards, text and buttons never change (main actions stay green, second and ad actions blue). Written
    /// once here; <see cref="UiDialogFrame.SetTier"/> is how a dialog and the result overlay apply it.
    /// </summary>
    public static class DialogTint
    {
        /// <summary>Whether <paramref name="element"/> takes the tier look: the frame and the ribbon only.</summary>
        public static bool TakesTierTint(DialogElement element) => element == DialogElement.Frame || element == DialogElement.Ribbon;

        /// <summary>The tier whose look <paramref name="element"/> takes on a level of <paramref name="tier"/>; Normal for every other part.</summary>
        public static DifficultyTier TierOf(DialogElement element, DifficultyTier tier) => TakesTierTint(element) ? tier : DifficultyTier.Normal;
    }
}
