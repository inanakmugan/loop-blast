namespace LoopBlast.Runtime
{
    /// <summary>The toy button images of the dialogs (Module 45, D80).</summary>
    public enum DialogButtonImage
    {
        /// <summary>toy_button_yellow: the main action, and paid or special actions.</summary>
        Yellow,

        /// <summary>toy_button_blue: the second action.</summary>
        Blue,

        /// <summary>toy_button_red: leaving or giving up.</summary>
        Red,

        /// <summary>toy_button_grey: any button while disabled.</summary>
        Grey
    }

    /// <summary>
    /// Which toy image a dialog button shows (Module 45, D80): one main action per screen is yellow (ART-STYLE principle
    /// 4), and a paid or special action is usually that main action, so it is yellow too and keeps its price or coin;
    /// the second action is blue, leaving red, and every kind is grey while disabled. Written once here;
    /// <see cref="UiKitSet.ToyButtonOf"/> resolves it to sprites. A pure function, so the rule is tested without art.
    /// </summary>
    public static class DialogButtonStyle
    {
        /// <summary>The image of a <paramref name="kind"/> button, enabled or not.</summary>
        public static DialogButtonImage ImageOf(UiButtonKind kind, bool isEnabled)
        {
            if (!isEnabled)
            {
                return DialogButtonImage.Grey;
            }

            switch (kind)
            {
                case UiButtonKind.Second:
                    return DialogButtonImage.Blue;
                case UiButtonKind.Leave:
                case UiButtonKind.Cancel:
                    return DialogButtonImage.Red;
                default:
                    return DialogButtonImage.Yellow;
            }
        }
    }
}
