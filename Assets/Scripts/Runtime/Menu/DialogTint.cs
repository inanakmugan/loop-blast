using LoopBlast.Meta;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>The parts of a dialog the tier tint rule decides about.</summary>
    public enum DialogElement
    {
        /// <summary>The panel's outer frame.</summary>
        Frame,

        /// <summary>The panel's inner face, under the text.</summary>
        Inner,

        /// <summary>The dialog's title.</summary>
        Title,

        /// <summary>Body text.</summary>
        Text,

        /// <summary>A main action's face (Continue, Retry, Buy...).</summary>
        PrimaryButton,

        /// <summary>A main action's shadow.</summary>
        PrimaryButtonShadow,

        /// <summary>A secondary action's face, ad actions such as x2 included.</summary>
        SecondaryButton,

        /// <summary>A secondary action's shadow.</summary>
        SecondaryButtonShadow
    }

    /// <summary>
    /// The tier tint rule of every dialog of a level (Module 33 follow-up, D65): on Hard and Very
    /// Hard levels the tier colour goes on the panel's outer frame and the title only; the inner
    /// panel and the text keep their light normal colours so the text stays readable, and buttons
    /// never take the tint (main actions stay green, secondary and ad actions the secondary
    /// colour). On Normal levels <see cref="UiConfig.Tinted"/> changes nothing, so dialogs look as
    /// before. Written once here; <see cref="DialogView.ApplyTier"/> and the result overlay use it.
    /// </summary>
    public static class DialogTint
    {
        /// <summary>Whether <paramref name="element"/> takes the tier colour: the frame and the title only.</summary>
        public static bool TakesTierTint(DialogElement element) => element == DialogElement.Frame || element == DialogElement.Title;

        /// <summary>The colour of <paramref name="element"/> on a level of <paramref name="tier"/>.</summary>
        public static Color ColorOf(UiConfig config, DifficultyTier tier, DialogElement element)
        {
            var normal = NormalColorOf(config, element);
            return TakesTierTint(element) ? config.Tinted(normal, tier) : normal;
        }

        /// <summary>Applies the rule to <paramref name="panel"/> and <paramref name="title"/>; buttons keep the colours they were built with.</summary>
        public static void Apply(UiConfig config, DifficultyTier tier, UiPanel panel, TMPro.TextMeshPro title)
        {
            panel.SetColors(ColorOf(config, tier, DialogElement.Frame), ColorOf(config, tier, DialogElement.Inner));
            title.color = ColorOf(config, tier, DialogElement.Title);
        }

        private static Color NormalColorOf(UiConfig config, DialogElement element)
        {
            switch (element)
            {
                case DialogElement.Frame:
                    return config.PanelColor;
                case DialogElement.Inner:
                    return config.PanelInnerColor;
                case DialogElement.PrimaryButton:
                    return config.ButtonColor;
                case DialogElement.PrimaryButtonShadow:
                    return config.ButtonShadowColor;
                case DialogElement.SecondaryButton:
                    return config.SecondaryButtonColor;
                case DialogElement.SecondaryButtonShadow:
                    return config.SecondaryButtonShadowColor;
                default:
                    return config.TextColor;
            }
        }
    }
}
