using System;
using System.Collections.Generic;
using System.Linq;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Art > Import UI Kit (Module 40, D74): asks for the folder holding the kit sources (kept outside
    /// the repository; the last choice is remembered in EditorPrefs), runs <see cref="UiKitRecipe"/> on each, writes
    /// them to Assets/Art/UI/Kit, sets their importers (slice borders included), packs the sprites into their own
    /// atlas, leaves the opaque background outside any atlas, and fills the sprite fields of the
    /// <see cref="UiKitSet"/> asset. Module 41: the dialog kit, and the tier images made from two of its sprites, which go
    /// into a second atlas so the kit atlas keeps room. Module 42 (D76): the coin pack pictures, the medals, the pause
    /// and effects icons and the booster badges, none sliced, in the kit atlas. Module 43 (D78): the toy_ parts drawn by
    /// Tools/ToyKit/toy_kit.py, imported as drawn (no haze clearing, crop or resample; a source of another size than its
    /// config entry is refused), at their own pixels per unit, with their borders, the background outside any atlas and
    /// the rest in their own atlas; the kit set takes each with its room and lip. Follows Import UI Icons: every source is checked before anything is written and
    /// every write is compared first, so a second run changes nothing.
    /// </summary>
    public static class ImportUiKit
    {
        /// <summary>Where the kit PNGs go.</summary>
        public const string OutputFolder = "Assets/Art/UI/Kit";

        /// <summary>The kit set the Menu and Game scenes reference; Build Display Font fills its font fields.</summary>
        public const string KitSetPath = "Assets/Art/UI/UiKit.asset";

        /// <summary>The sprite atlas (V2) of the kit; the UI icon atlas would outgrow its maximum size.</summary>
        public const string AtlasPath = "Assets/Art/UI/UiKit.spriteatlasv2";

        /// <summary>The sprite atlas (V2) of the tier images (Module 41).</summary>
        public const string TierAtlasPath = "Assets/Art/UI/UiKitTiers.spriteatlasv2";

        /// <summary>
        /// The sprite atlas (V2) of the toy parts (Module 43): the kit atlas would pack too close to its maximum. Module 44
        /// adds the level parts to it: about 1.0 Mpx of sprites against 4.19 Mpx at its 2048 maximum, so no split. Module 45
        /// adds the 11 dialog parts: about 2.2 Mpx, still one atlas.
        /// </summary>
        public const string ToyAtlasPath = "Assets/Art/UI/UiKitToy.spriteatlasv2";

        /// <summary>The EditorPrefs key of the last source folder.</summary>
        public const string SourceFolderPref = "LoopBlast.UiKitSourceFolder";

        private const string CommandName = "Import UI Kit";

        // Source file -> serialized field of UiKitSet.
        private static readonly Dictionary<string, string> Fields = new Dictionary<string, string>
        {
            { UiKitRecipe.Files.Background, "background" },
            { UiKitRecipe.Files.NodeCurrent, "nodeCurrent" },
            { UiKitRecipe.Files.NodeWon, "nodeWon" },
            { UiKitRecipe.Files.NodeLocked, "nodeLocked" },
            { UiKitRecipe.Files.NodeHard, "nodeHard" },
            { UiKitRecipe.Files.NodeVeryHard, "nodeVeryHard" },
            { UiKitRecipe.Files.Path, "path" },
            { UiKitRecipe.Files.ButtonPlay, "buttonPlay" },
            { UiKitRecipe.Files.ButtonGreen, "buttonGreen" },
            { UiKitRecipe.Files.TopbarPill, "pill" },
            { UiKitRecipe.Files.ButtonRound, "buttonRound" },
            { UiKitRecipe.Files.MedallionDisc, "medallionDisc" },
            { UiKitRecipe.Files.BadgeAlert, "badgeAlert" },
            { UiKitRecipe.Files.TabbarBg, "tabBar" },
            { UiKitRecipe.Files.TabSelected, "tabSelected" },
            { UiKitRecipe.Files.IconGear, "iconGear" },
            { UiKitRecipe.Files.IconPlus, "iconPlus" },
            { UiKitRecipe.Files.IconCheck, "iconCheck" },
            { UiKitRecipe.Files.DialogPanel, "dialogPanel" },
            { UiKitRecipe.Files.DialogPanelHard, "dialogPanelHard" },
            { UiKitRecipe.Files.DialogPanelVeryHard, "dialogPanelVeryHard" },
            { UiKitRecipe.Files.DialogTitle, "dialogTitle" },
            { UiKitRecipe.Files.DialogTitleHard, "dialogTitleHard" },
            { UiKitRecipe.Files.DialogTitleVeryHard, "dialogTitleVeryHard" },
            { UiKitRecipe.Files.CardInner, "cardInner" },
            { UiKitRecipe.Files.ProgressTrack, "progressTrack" },
            { UiKitRecipe.Files.ProgressFill, "progressFill" },
            { UiKitRecipe.Files.SliderKnob, "sliderKnob" },
            { UiKitRecipe.Files.ButtonBlue, "buttonBlue" },
            { UiKitRecipe.Files.ButtonRed, "buttonRed" },
            { UiKitRecipe.Files.ButtonGrey, "buttonGrey" },
            { UiKitRecipe.Files.ButtonRoundRed, "buttonRoundRed" },
            { UiKitRecipe.Files.IconClose, "iconClose" },
            { UiKitRecipe.Files.IconResume, "iconResume" },
            { UiKitRecipe.Files.IconRestart, "iconRestart" },
            { UiKitRecipe.Files.IconHome, "iconHome" },
            { UiKitRecipe.Files.IconSound, "iconSound" },
            { UiKitRecipe.Files.IconSoundOff, "iconSoundOff" },
            { UiKitRecipe.Files.IconMusic, "iconMusic" },
            { UiKitRecipe.Files.IconVibration, "iconVibration" },
            { UiKitRecipe.Files.CoinPack1, "coinPack1" },
            { UiKitRecipe.Files.CoinPack2, "coinPack2" },
            { UiKitRecipe.Files.CoinPack3, "coinPack3" },
            { UiKitRecipe.Files.CoinPack4, "coinPack4" },
            { UiKitRecipe.Files.CoinPack5, "coinPack5" },
            { UiKitRecipe.Files.CoinPack6, "coinPack6" },
            { UiKitRecipe.Files.MedalGold, "medalGold" },
            { UiKitRecipe.Files.MedalSilver, "medalSilver" },
            { UiKitRecipe.Files.MedalBronze, "medalBronze" },
            { UiKitRecipe.Files.IconPause, "iconPause" },
            { UiKitRecipe.Files.IconEffects, "iconEffects" },
            { UiKitRecipe.Files.BadgeBlue, "badgeBlue" },
            { UiKitRecipe.Files.BadgeGreen, "badgeGreen" }
        };

        // Module 43: toy part -> serialized ToySprite field of UiKitSet (its sprite, room and lip).
        private static readonly Dictionary<string, string> ToyFields = new Dictionary<string, string>
        {
            { UiKitRecipe.Files.ToyMenuBg, "toyBackground" },
            { UiKitRecipe.Files.ToyPillNavy, "toyPill" },
            { UiKitRecipe.Files.ToyButtonSquareOrange, "toyButtonSquareOrange" },
            { UiKitRecipe.Files.ToyButtonRoundNavy, "toyButtonRoundNavy" },
            { UiKitRecipe.Files.ToyButtonRoundBlue, "toyButtonRoundBlue" },
            { UiKitRecipe.Files.ToyPlateNavy, "toyPlate" },
            { UiKitRecipe.Files.ToyBadgeRed, "toyBadge" },
            { UiKitRecipe.Files.ToyButtonYellow, "toyButtonYellow" },
            { UiKitRecipe.Files.ToyPathGold, "toyPathGold" },
            { UiKitRecipe.Files.ToyPathCream, "toyPathCream" },
            { UiKitRecipe.Files.ToyTabbar, "toyTabBar" },
            { UiKitRecipe.Files.ToyTabSelected, "toyTabSelected" },
            { UiKitRecipe.Files.ToyGlow, "toyGlow" },
            { UiKitRecipe.Files.ToyNodeCurrent, "toyNodeCurrent" },
            { UiKitRecipe.Files.ToyNodeWon, "toyNodeWon" },
            { UiKitRecipe.Files.ToyNodeLocked, "toyNodeLocked" },
            { UiKitRecipe.Files.ToyNodeHard, "toyNodeHard" },
            { UiKitRecipe.Files.ToyNodeVeryHard, "toyNodeVeryHard" },

            // Module 44 (D79): the level screen.
            { UiKitRecipe.Files.ToyButtonPause, "toyButtonPause" },
            { UiKitRecipe.Files.ToyPlatePurple, "toyPlatePurple" },
            { UiKitRecipe.Files.ToyPlateRed, "toyPlateRed" },
            { UiKitRecipe.Files.ToyPlateMagenta, "toyPlateMagenta" },
            { UiKitRecipe.Files.ToySlot, "toySlot" },
            { UiKitRecipe.Files.ToyDisc, "toyDisc" },
            { UiKitRecipe.Files.ToyBadgeCountNavy, "toyBadgeCountNavy" },
            { UiKitRecipe.Files.ToyBadgeCountGreen, "toyBadgeCountGreen" },

            // Module 45 (D80): the dialogs.
            { UiKitRecipe.Files.ToyPanelBlue, "toyPanelBlue" },
            { UiKitRecipe.Files.ToyPanelRed, "toyPanelRed" },
            { UiKitRecipe.Files.ToyPanelMagenta, "toyPanelMagenta" },
            { UiKitRecipe.Files.ToyCardCream, "toyCardCream" },
            { UiKitRecipe.Files.ToyButtonBlue, "toyButtonBlue" },
            { UiKitRecipe.Files.ToyButtonRed, "toyButtonRed" },
            { UiKitRecipe.Files.ToyButtonGrey, "toyButtonGrey" },
            { UiKitRecipe.Files.ToyButtonClose, "toyButtonClose" },
            { UiKitRecipe.Files.ToyTrack, "toyTrack" },
            { UiKitRecipe.Files.ToyFill, "toyFill" },
            { UiKitRecipe.Files.ToyKnob, "toyKnob" }
        };

        private const string SpriteProperty = ".sprite";
        private const string RoomProperty = ".room";
        private const string LipProperty = ".lip";

        [MenuItem("Loop Blast/Art/Import UI Kit")]
        private static void RunFromMenu()
        {
            UiSpriteImport.RunFromMenu(CommandName, SourceFolderPref, "Folder with the UI kit sources", folder =>
            {
                var config = UiKitImportConfigDefaults.LoadOrCreate(out var isCreated);
                if (config == null)
                {
                    return UiImportResult.Failure($"{UiKitImportConfig.AssetPath} could not be created.");
                }

                if (isCreated)
                {
                    Debug.Log($"{CommandName}: created {UiKitImportConfig.AssetPath} with the defaults.");
                }

                return Run(folder, OutputFolder, KitSetPath, AtlasPath, TierAtlasPath, ToyAtlasPath, config);
            });
        }

        /// <summary>
        /// Imports the kit from <paramref name="sourceFolder"/> (a folder anywhere on disk) into
        /// <paramref name="outputFolder"/>, packs the sprites into <paramref name="atlasPath"/>, the tier images made from
        /// them into <paramref name="tierAtlasPath"/>, the toy parts but their background into <paramref name="toyAtlasPath"/>
        /// and fills the kit set at <paramref name="kitSetPath"/> (all under Assets/). Every source is read, processed and
        /// checked against its border, and every tier image made, before anything is written; any error stops the run
        /// with nothing changed.
        /// </summary>
        public static UiImportResult Run(string sourceFolder, string outputFolder, string kitSetPath, string atlasPath, string tierAtlasPath,
            string toyAtlasPath, UiKitImportConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            var configErrors = config.Validate();
            if (configErrors.Count > 0)
            {
                return UiImportResult.Failure(configErrors.Select(error => $"{UiKitImportConfig.AssetPath}: {error}").ToArray());
            }

            var errors = UiSpriteImport.Load(sourceFolder, UiKitRecipe.FileNames, (name, source) => Process(name, source, config), out var sources);
            if (errors.Count > 0)
            {
                return new UiImportResult(null, errors);
            }

            var images = sources.ToList();
            var tierErrors = new List<string>();
            foreach (var tier in config.Tiers)
            {
                try
                {
                    var source = sources.First(image => image.Name == tier.Source).Image;
                    images.Add((tier.File, UiKitRecipe.ShiftHue(source, tier.Hue, tier.SaturationFactor, tier.ValueFactor, config.TierKeptSaturation,
                        config.TierFullSaturation)));
                }
                catch (ArgumentException exception)
                {
                    tierErrors.Add($"{tier.File} from {tier.Source}: {exception.Message}");
                }
            }

            if (tierErrors.Count > 0)
            {
                return new UiImportResult(null, tierErrors);
            }

            var changes = new List<string>();
            var paths = images.Select(image => UiSpriteImport.OutputPath(outputFolder, image.Name)).ToList();
            UiSpriteImport.EnsureFolder(outputFolder, changes);
            for (var i = 0; i < paths.Count; i++)
            {
                UiSpriteImport.WritePng(paths[i], images[i].Image, IsBackground(images[i].Name), changes);
            }

            for (var i = 0; i < paths.Count; i++)
            {
                UiSpriteImport.ApplyImporter(paths[i], SettingsOf(images[i].Name, images[i].Image, config), changes);
            }

            var sprites = UiSpriteImport.LoadSprites(paths, out var error);
            if (error != null)
            {
                return new UiImportResult(changes, new[] { error });
            }

            EnsureAtlas(atlasPath, UiKitRecipe.SpriteFiles, outputFolder, config, changes);
            EnsureAtlas(tierAtlasPath, UiKitRecipe.TierFiles, outputFolder, config, changes);
            EnsureAtlas(toyAtlasPath, UiKitRecipe.ToySpriteFiles, outputFolder, config, changes);
            UiSpriteImport.EnsureReferences<UiKitSet>(kitSetPath,
                sprites.ToDictionary(pair => FieldOf(pair.Key), pair => (UnityEngine.Object)pair.Value), changes);
            var faces = new Dictionary<string, int>();
            foreach (var file in UiKitRecipe.ToyFiles)
            {
                var entry = config.ToyEntryOf(file);
                faces.Add(ToyFields[file] + RoomProperty, entry.Room);
                faces.Add(ToyFields[file] + LipProperty, entry.Lip);
            }

            UiSpriteImport.EnsureInts<UiKitSet>(kitSetPath, faces, changes);
            UiSpriteImport.Finish(changes);
            return new UiImportResult(changes, null);
        }

        private static void EnsureAtlas(string atlasPath, IReadOnlyList<string> names, string outputFolder, UiKitImportConfig config, List<string> changes)
        {
            var paths = names.Select(name => UiSpriteImport.OutputPath(outputFolder, name)).ToList();
            UiSpriteImport.EnsureFolder(UiSpriteImport.ParentFolder(atlasPath), changes);
            UiSpriteImport.EnsureAtlas(atlasPath, paths, config.AtlasPadding, config.AtlasMaxSize, config.FilterMode, config.AtlasCompression,
                config.AtlasCrunchedCompression, changes);
        }

        // A tier image has its source's size and border.
        private static UiKitSpriteEntry EntryOf(string name, UiKitImportConfig config)
        {
            var tier = config.Tiers.FirstOrDefault(entry => entry.File == name);
            return config.EntryOf(tier != null ? tier.Source : name);
        }

        private static bool IsBackground(string name) => name == UiKitRecipe.Files.Background || name == UiKitRecipe.Files.ToyMenuBg;

        private static string FieldOf(string name) => UiKitRecipe.IsToy(name) ? ToyFields[name] + SpriteProperty : Fields[name];

        // The processed image; a border that leaves nothing to stretch is refused here, before any write.
        private static RgbaImage Process(string name, RgbaImage source, UiKitImportConfig config)
        {
            if (UiKitRecipe.IsToy(name))
            {
                // Module 43 (D78): as drawn. The entry's border and face were checked against this size by Validate.
                var toy = config.ToyEntryOf(name);
                var drawn = UiKitRecipe.ProcessToy(source, toy.Width, toy.Height);
                return IsBackground(name) ? UiKitRecipe.ProcessBackground(drawn, config.BackgroundMaxSize) : drawn;
            }

            if (IsBackground(name))
            {
                return UiKitRecipe.ProcessBackground(source, config.BackgroundMaxSize);
            }

            var entry = config.EntryOf(name);
            var image = UiKitRecipe.Process(source, entry.LongestSide, config.AlphaThreshold);
            var borderError = entry.BorderError(image.Width, image.Height);
            if (borderError != null)
            {
                throw new ArgumentException(borderError);
            }

            return entry.Finish(image);
        }

        // Atlas sprites stay uncompressed (the atlas compresses); the background carries its own compression.
        private static UiSpriteSettings SettingsOf(string name, RgbaImage image, UiKitImportConfig config)
        {
            var isToy = UiKitRecipe.IsToy(name);
            var pixelsPerUnit = isToy ? config.ToyPixelsPerUnit : config.PixelsPerUnit;
            if (IsBackground(name))
            {
                return new UiSpriteSettings(pixelsPerUnit, Vector4.zero, config.BackgroundMaxSize, config.FilterMode,
                    config.BackgroundCompression, true);
            }

            var maxSize = UiKitRecipe.PowerOfTwoFor(Math.Max(image.Width, image.Height), UiIconImportConfig.MinTextureSize);
            if (isToy)
            {
                return new UiSpriteSettings(pixelsPerUnit, config.ToyEntryOf(name).Border, maxSize, config.FilterMode,
                    TextureImporterCompression.Uncompressed, false);
            }

            return new UiSpriteSettings(config.PixelsPerUnit, EntryOf(name, config).Border, maxSize, config.FilterMode,
                TextureImporterCompression.Uncompressed, false);
        }
    }
}
