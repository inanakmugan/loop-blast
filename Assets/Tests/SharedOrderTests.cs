using System.IO;
using System.Linq;
using LoopBlast.Runtime;
using LoopBlast.Serialization;
using LoopBlast.Simulation;
using LoopBlast.TestSupport;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 54: overlapping parts whose order shows never leave it to a tie, which Unity breaks differently with the SRP
    /// Batcher on and off. Each pair has a sorting order or a camera distance of its own.
    /// </summary>
    public sealed class SharedOrderTests
    {
        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string GameplaySpritesPath = "Assets/Art/GameplaySprites.asset";
        private const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";
        private const string UiIconsPath = "Assets/Art/UI/UiIcons.asset";
        private const string UiKitPath = "Assets/Art/UI/UiKit.asset";
        private const string TutorialsPath = "Assets/Resources/Tutorial/tutorials.json";

        private UiConfig config;
        private EffectsConfig effects;
        private SpriteLibrary sprites;
        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<UiConfig>();
            effects = AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath);
            sprites = new SpriteLibrary(
                AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath), AssetDatabase.LoadAssetAtPath<GameplaySprites>(GameplaySpritesPath),
                AssetDatabase.LoadAssetAtPath<UiIconSet>(UiIconsPath), effects, AssetDatabase.LoadAssetAtPath<UiKitSet>(UiKitPath));
            root = new GameObject("SharedOrderTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            sprites?.Dispose();
            Object.DestroyImmediate(config);
        }

        // As on the Board: the bar comes out of the housing's slot.
        [Test]
        public void DoorCard_BarOverHousing()
        {
            var view = new IntroCardView(root.transform, sprites, config, effects, 0);
            view.Configure(DoorCard(), null);

            Assert.Greater(PartWith(view, sprites.Art.DoorBar).sortingOrder, PartWith(view, sprites.Art.DoorHousing).sortingOrder);
        }

        // The parts are pooled: a card shown after the Door's has no part left on the housing's order.
        [Test]
        public void CardAfterTheDoor_EveryPartOnOneOrderAgain()
        {
            var view = new IntroCardView(root.transform, sprites, config, effects, 0);
            view.Configure(DoorCard(), null);
            var order = PartWith(view, sprites.Art.DoorBar).sortingOrder;

            view.Configure(CardOf(13, "Keys and Locks"), null);

            Assert.AreEqual(order, PartWith(view, sprites.Art.Key).sortingOrder);
            Assert.AreEqual(order, PartWith(view, sprites.Art.Lock).sortingOrder);
        }

        [Test]
        public void SnakeCard_ShadowNestBodyHead_EachOverTheOneBefore()
        {
            var view = new IntroCardView(root.transform, sprites, config, effects, 0);
            view.Configure(CardOf(25, "Snake"), null);
            var snake = view.Root.Find("Picture/Snake");

            var orders = new[] { "BodyShadow", "Nest", "Body", "Head" }.Select(name => snake.Find(name).GetComponent<Renderer>().sortingOrder).ToList();

            CollectionAssert.IsOrdered(orders);
            CollectionAssert.AllItemsAreUnique(orders);
        }

        // The highest Tray lies on top of the stack; the camera looks along +z, so the nearer one has the lower z.
        [Test]
        public void GateTrays_EachNearerThanTheOneUnderIt()
        {
            var view = new ConveyorView(root.transform, effects, this, sprites);
            var trays = root.transform.Find("Conveyor");

            for (var i = 1; i < Layout.GateTrayStackCount; i++)
            {
                var upper = trays.Find("GateTray" + i).position;
                var lower = trays.Find("GateTray" + (i - 1)).position;
                Assert.Greater(upper.y, lower.y);
                Assert.Less(upper.z, lower.z, "Tray " + i);
            }

            Assert.AreEqual((Vector2)trays.Find("GateTray" + (Layout.GateTrayStackCount - 1)).position, view.TopGateTrayPosition, "an Add Tray flight lands there");
        }

        // Debris and refilled Cubes share the marks' order and stay at distance 0.
        [Test]
        public void SurpriseMark_FartherThanWhatFliesOverIt()
        {
            Assert.AreEqual(Layout.Sorting.SurpriseMark, Layout.Sorting.RefillFlight);
            var level = new LevelBuilder().WithSurprise(2, 4).Build();
            var shots = new ShotEffects(root.transform, effects, this, _ => { }, _ => { }, sprites);
            var board = new BoardRenderer(root.transform, shots);
            board.Build(level, level.Palette.Entries.Select(_ => Color.white).ToList());
            board.ResetFrom(new Sim(level, SimConfigData.Default).State.BoardView);

            var mark = root.transform.Find("Board/SurpriseMark");

            Assert.IsNotNull(mark, "the mark");
            Assert.IsTrue(mark.gameObject.activeSelf, "a Surprise Cube with Cubes on every side shows its mark");
            Assert.Greater(mark.position.z, shots.Root.Find("Debris0_0").position.z);
            Assert.AreEqual(0f, root.transform.Find("Board").position.z, "refilled Cubes fly in the Board's own plane");
        }

        [Test]
        public void DefeatedCard_LeavingHeartOverTheOneThatStays_BothOverTheCard()
        {
            var card = new DefeatedCardView(root.transform, sprites, config, 0).Root;
            var staying = card.Find("Heart").GetComponent<SpriteRenderer>().sortingOrder;

            Assert.Greater(card.Find("LeavingHeart").GetComponent<SpriteRenderer>().sortingOrder, staying);
            Assert.Greater(staying, UiLayout.DialogLayer.Inner);
        }

        private static IntroCard DoorCard() => CardOf(16, "Door");

        // The card a player reaching the level sees first; checked by its title, so a moved unlock level is named.
        private static IntroCard CardOf(int level, string title)
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(level);
            Assert.IsTrue(test.Session.TryStartLevel(level));
            var intro = LevelIntroPresenter.ForLevel(TutorialScriptJson.Read(File.ReadAllText(TutorialsPath)), test.Session, level);
            Assert.IsTrue(intro.TryOpenNext(), "level " + level + " opens a card");
            Assert.AreEqual(title, intro.Current.Title);
            return intro.Current;
        }

        private static SpriteRenderer PartWith(IntroCardView view, Sprite sprite) =>
            view.Root.Find("Picture").GetComponentsInChildren<SpriteRenderer>().Single(part => SpriteAssert.IsSameAsset(sprite, part.sprite));
    }
}
