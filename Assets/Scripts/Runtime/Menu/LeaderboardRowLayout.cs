using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Leaderboard page (Module 42, D76; Module 46 on the toy kit, D81), pure: which ranks show a medal, how tall it
    /// is, where the rank number sits on its round face, which card a row takes, where each part of a row goes, and the
    /// page's list area inside the blue panel. Row parts are in row-local units around the card face's centre.
    /// </summary>
    public static class LeaderboardRowLayout
    {
        /// <summary>Places with a medal: gold, silver and bronze.</summary>
        public const int MedalCount = 3;

        /// <summary>Whether <paramref name="rank"/> shows a medal instead of the plain number.</summary>
        public static bool HasMedal(int rank) => rank >= 1 && rank <= MedalCount;

        /// <summary>A medal's drawn height: a share of the row card's face height.</summary>
        public static float MedalHeight(float faceHeight, float fraction) => faceHeight * fraction;

        /// <summary>
        /// Centre of the rank number on a medal centred at <paramref name="medalCenter"/>: <paramref name="faceCenterY"/>
        /// of the medal's height up from its bottom.
        /// </summary>
        public static Vector2 NumberCenter(Vector2 medalCenter, float medalHeight, float faceCenterY) =>
            medalCenter + new Vector2(0f, (faceCenterY - 0.5f) * medalHeight);

        /// <summary>The card a row sits on (D81): yellow for the player's own row, cream for the others.</summary>
        public static ToyCardImage CardOf(bool isPlayer) => isPlayer ? ToyCardImage.Yellow : ToyCardImage.Cream;

        /// <summary>
        /// The distance between two row centres: the card face, the lip under it (reserved as in Module 45) and the visible
        /// gap, so every visible gap between two cards is <paramref name="gap"/>.
        /// </summary>
        public static float Pitch(float faceHeight, float lip, float gap) => faceHeight + lip + gap;

        /// <summary>
        /// The parts of a row whose card face is <paramref name="rowWidth"/> wide, left to right: the rank column, the
        /// avatar disc (moved by <paramref name="avatarOffset"/>), the name, and the levels right aligned, with
        /// <paramref name="padding"/> inside the card and <paramref name="columnGap"/> between the parts.
        /// </summary>
        public static LeaderboardRowParts Parts(float rowWidth, float faceHeight, in LeaderboardRowSizes sizes)
        {
            var left = -rowWidth / 2f + sizes.Padding;
            var right = rowWidth / 2f - sizes.Padding;
            var rankCenter = new Vector2(left + sizes.RankWidth / 2f, 0f);
            var avatarLeft = left + sizes.RankWidth + sizes.ColumnGap;
            var avatarCenter = new Vector2(avatarLeft + sizes.AvatarSize / 2f, 0f) + sizes.AvatarOffset;
            var nameLeft = avatarLeft + sizes.AvatarSize + sizes.ColumnGap;
            var levelsLeft = right - sizes.LevelsWidth;
            var nameRight = levelsLeft - sizes.ColumnGap;
            var lineHeight = Mathf.Min(faceHeight, sizes.LineHeight);
            var name = Rect.MinMaxRect(nameLeft, -lineHeight / 2f, nameRight, lineHeight / 2f);
            var levels = Rect.MinMaxRect(levelsLeft, -lineHeight / 2f, right, lineHeight / 2f);
            var avatarHalf = sizes.AvatarSize / 2f;
            var fits = name.width > 0f && sizes.RankWidth > 0f && sizes.LevelsWidth > 0f
                       && avatarCenter.x - avatarHalf >= rankCenter.x + sizes.RankWidth / 2f
                       && avatarCenter.x + avatarHalf <= nameLeft
                       && Mathf.Abs(avatarCenter.y) + avatarHalf <= faceHeight / 2f
                       && sizes.LineHeight <= faceHeight;
            return new LeaderboardRowParts(rankCenter, sizes.RankWidth, avatarCenter, name, levels, fits);
        }

        /// <summary>
        /// Whether an avatar disc of face <paramref name="faceSize"/>, moved up by <paramref name="offsetY"/>, with its lip
        /// (<paramref name="lipFraction"/> of the face) under it, keeps a visible margin to the top and bottom of a row card
        /// whose face is <paramref name="cardFaceHeight"/> tall (Module 47: the larger avatar disc).
        /// </summary>
        public static bool AvatarClearsCard(float faceSize, float offsetY, float lipFraction, float cardFaceHeight)
        {
            var half = cardFaceHeight / 2f;
            return offsetY + faceSize / 2f < half && faceSize / 2f + faceSize * lipFraction - offsetY < half;
        }

        /// <summary>
        /// Centre of the "Demo" note on a panel of <paramref name="panelSize"/>: one <paramref name="gap"/> under the title
        /// plate's lip (<paramref name="titlePlateDrop"/> is the plate face's centre below the top edge plus its lip).
        /// </summary>
        public static float DemoCenterY(Vector2 panelSize, float titlePlateDrop, float titlePlateHeight, float gap, float demoLineHeight) =>
            panelSize.y / 2f - titlePlateDrop - titlePlateHeight / 2f - gap - demoLineHeight / 2f;

        /// <summary>
        /// The list area inside the panel face: across the face less <paramref name="padding"/>.x, from one
        /// <paramref name="gap"/> under the "Demo" note down to the face's content edge, <paramref name="padding"/>.y above
        /// its bottom, which clears the panel's lower tone band. Every drawn row lies wholly inside it.
        /// </summary>
        public static Rect ListArea(Vector2 panelSize, Vector2 padding, float titlePlateDrop, float titlePlateHeight, float gap, float demoLineHeight)
        {
            var top = DemoCenterY(panelSize, titlePlateDrop, titlePlateHeight, gap, demoLineHeight) - demoLineHeight / 2f - gap;
            return Rect.MinMaxRect(-panelSize.x / 2f + padding.x, -panelSize.y / 2f + padding.y, panelSize.x / 2f - padding.x, top);
        }

        /// <summary>
        /// The height the scroll measures rows against (Module 46 follow-up): the list area and one row gap, since the last
        /// card has no gap under it; at the farthest scroll the last card's lip rests on the list area's bottom.
        /// </summary>
        public static float ScrollViewHeight(Rect listArea, float gap) => listArea.height + gap;

        /// <summary>
        /// Whether a row whose face is centred at <paramref name="centerY"/> is drawn: only while the whole card, reaching
        /// <paramref name="above"/> over its centre and <paramref name="below"/> under it (face and lip), lies inside
        /// <paramref name="listArea"/>, so nothing of a row ever shows past the list area and no cover is needed.
        /// </summary>
        public static bool IsRowShown(float centerY, Rect listArea, float above, float below) =>
            centerY + above <= listArea.yMax + FitTolerance && centerY - below >= listArea.yMin - FitTolerance;

        // Float rounding allowed where a card's edge meets the list's edge (second follow-up): far below a visible size.
        private const float FitTolerance = 0.0001f;

        /// <summary>
        /// Centre of row <paramref name="index"/>'s card face (Module 46 follow-up): the first card's top on the list area's
        /// top (<paramref name="listTop"/>), rows <paramref name="pitch"/> apart, moved up by <paramref name="scroll"/>.
        /// </summary>
        public static float RowCenterY(int index, float listTop, float pitch, float faceHeight, float scroll) =>
            listTop - index * pitch - faceHeight / 2f + scroll;
    }

    /// <summary>The sizes a Leaderboard row is laid out with (UiConfig, Module 46).</summary>
    public readonly struct LeaderboardRowSizes
    {
        /// <summary>Creates the sizes.</summary>
        public LeaderboardRowSizes(float padding, float rankWidth, float columnGap, float avatarSize, Vector2 avatarOffset, float levelsWidth,
            float lineHeight)
        {
            Padding = padding;
            RankWidth = rankWidth;
            ColumnGap = columnGap;
            AvatarSize = avatarSize;
            AvatarOffset = avatarOffset;
            LevelsWidth = levelsWidth;
            LineHeight = lineHeight;
        }

        /// <summary>Space inside the card at its left and right ends.</summary>
        public float Padding { get; }

        /// <summary>Width of the rank column (the number or the medal).</summary>
        public float RankWidth { get; }

        /// <summary>Gap between the rank column, the avatar, the name and the levels.</summary>
        public float ColumnGap { get; }

        /// <summary>The avatar disc's face side.</summary>
        public float AvatarSize { get; }

        /// <summary>The avatar disc's offset from its place.</summary>
        public Vector2 AvatarOffset { get; }

        /// <summary>Width of the right-aligned "N levels".</summary>
        public float LevelsWidth { get; }

        /// <summary>Height of a text line in the row (the row text size).</summary>
        public float LineHeight { get; }
    }

    /// <summary>Where a Leaderboard row's parts go, around the card face's centre (Module 46).</summary>
    public readonly struct LeaderboardRowParts
    {
        /// <summary>Creates the parts.</summary>
        public LeaderboardRowParts(Vector2 rankCenter, float rankWidth, Vector2 avatarCenter, Rect name, Rect levels, bool fits)
        {
            RankCenter = rankCenter;
            RankWidth = rankWidth;
            AvatarCenter = avatarCenter;
            Name = name;
            Levels = levels;
            Fits = fits;
        }

        /// <summary>Centre of the rank number or medal.</summary>
        public Vector2 RankCenter { get; }

        /// <summary>Width of the rank column; a medal is fitted inside it.</summary>
        public float RankWidth { get; }

        /// <summary>Centre of the avatar disc's face.</summary>
        public Vector2 AvatarCenter { get; }

        /// <summary>The name's text box, left aligned.</summary>
        public Rect Name { get; }

        /// <summary>The levels' text box, right aligned.</summary>
        public Rect Levels { get; }

        /// <summary>Whether every part has room, in order and inside the card, with none overlapping another.</summary>
        public bool Fits { get; }
    }
}
