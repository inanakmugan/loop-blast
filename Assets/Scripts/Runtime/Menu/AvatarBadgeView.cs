using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One avatar as the menus draw it (Module 47, D82): the white toy_avatar_disc, untinted, with the avatar picture
    /// fitted inside its face less <see cref="UiConfig.AvatarPictureMargin"/> on each side. The top bar and the picker
    /// use it as a toy button (its face is the tap area, with the press squash); the profile's large avatar and the
    /// Leaderboard rows draw it only. Built once; showing another avatar only swaps the picture's sprite.
    /// </summary>
    public sealed class AvatarBadgeView
    {
        private readonly SpriteLibrary sprites;
        private readonly SpriteRenderer disc;
        private readonly SpriteRenderer picture;
        private readonly float pictureSide;

        private AvatarBadgeView(Transform root, SpriteLibrary sprites, UiConfig config, float faceSize, SpriteRenderer disc, int pictureOrder,
            UiButton button)
        {
            Root = root;
            this.sprites = sprites;
            this.disc = disc;
            Button = button;
            FaceSize = faceSize;
            pictureSide = faceSize * (1f - 2f * config.AvatarPictureMargin);
            picture = sprites.MakeSprite(root, "Picture", sprites.Kit.AvatarOf(0), Color.white, pictureOrder);
            Index = -1;
        }

        /// <summary>
        /// A drawn avatar under <paramref name="parent"/>: the disc's face <paramref name="faceSize"/> across, centred on
        /// the root, the disc sorted at <paramref name="baseOrder"/> + the button face layer and the picture above it.
        /// </summary>
        public static AvatarBadgeView Make(Transform parent, string name, SpriteLibrary sprites, UiConfig config, float faceSize, int baseOrder)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var disc = sprites.MakeToy(root, "Disc", sprites.Kit.ToyAvatarDisc, new Vector2(faceSize, faceSize), Vector2.zero,
                baseOrder + UiLayout.DialogLayer.ButtonFace);
            return new AvatarBadgeView(root, sprites, config, faceSize, disc, baseOrder + UiLayout.DialogLayer.Icon, null);
        }

        /// <summary>
        /// An avatar button under <paramref name="parent"/> (the top bar, the picker): a toy button of the disc whose face,
        /// <paramref name="faceSize"/> across, is the tap area, with the picture on it.
        /// </summary>
        public static AvatarBadgeView MakeButton(Transform parent, string name, SpriteLibrary sprites, UiConfig config, float faceSize, int baseOrder)
        {
            var button = UiButton.MakeToy(parent, name, sprites, config, sprites.Kit.ToyAvatarDisc, new Vector2(faceSize, faceSize), 0f, baseOrder);
            return new AvatarBadgeView(button.Root, sprites, config, faceSize, null, baseOrder + UiLayout.DialogLayer.Icon, button);
        }

        /// <summary>The root; move it (or <see cref="Button"/>) to place the avatar.</summary>
        public Transform Root { get; }

        /// <summary>The button of an avatar made by <see cref="MakeButton"/>, else null.</summary>
        public UiButton Button { get; }

        /// <summary>The disc's face side.</summary>
        public float FaceSize { get; }

        /// <summary>The avatar shown, or -1 before the first <see cref="Show"/>.</summary>
        public int Index { get; private set; }

        /// <summary>Test hook: the picture's sprite (one of the kit's avatars).</summary>
        public Sprite PictureSprite => picture.sprite;

        /// <summary>Test hook: the disc's sprite and tint (white, untinted).</summary>
        public Color DiscColor => disc != null ? disc.color : Color.white;

        /// <summary>Shows avatar <paramref name="index"/> of the kit; nothing changes when it already shows.</summary>
        public void Show(int index)
        {
            if (index == Index)
            {
                return;
            }

            Index = index;
            picture.sprite = sprites.Kit.AvatarOf(index);
            picture.transform.localScale = picture.sprite != null ? SpriteLibrary.FitInside(picture.sprite, pictureSide) : Vector3.one;
            picture.transform.localPosition = Vector3.zero;
        }

        /// <summary>Places the root's centre (the face's centre) at <paramref name="position"/>.</summary>
        public void SetLocalPosition(Vector2 position)
        {
            if (Button != null)
            {
                Button.SetLocalPosition(position);
                return;
            }

            Root.localPosition = new Vector3(position.x, position.y, 0f);
        }
    }
}
