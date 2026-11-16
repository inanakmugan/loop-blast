using System;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Serialization;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Loads the tutorial data file from Resources (Module 35) once per Game scene
    /// and checks it against the unlock schedule and the card view's part pool.
    /// A missing, unreadable or invalid file throws once, naming every problem, as
    /// a broken config asset does: the setup must be fixed, not played around.
    /// </summary>
    public static class TutorialScriptLoader
    {
        /// <summary>The checked script for <paramref name="schedule"/> and <paramref name="config"/>; throws InvalidOperationException otherwise.</summary>
        public static TutorialScript Load(UnlockSchedule schedule, UiConfig config)
        {
            var asset = Resources.Load<TextAsset>(TutorialScriptJson.ResourcePath);
            if (asset == null)
            {
                throw new InvalidOperationException($"Assets/Resources/{TutorialScriptJson.ResourcePath}.json is missing.");
            }

            TutorialScript script;
            try
            {
                script = TutorialScriptJson.Read(asset.text);
            }
            catch (FormatException exception)
            {
                throw new InvalidOperationException($"The tutorial file could not be read: {exception.Message}", exception);
            }

            var errors = Check(script, schedule, config);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException($"The tutorial file is invalid: {string.Join(" ", errors)}");
            }

            return script;
        }

        /// <summary>Every problem of <paramref name="script"/>: the schedule checks and pictures larger than the view's pool.</summary>
        public static IReadOnlyList<string> Check(TutorialScript script, UnlockSchedule schedule, UiConfig config)
        {
            var errors = new List<string>(script.Validate(schedule));
            CheckPictures(script.FeatureCards, "Feature card", config, errors);

            // Module 36: the map's cards use the same card view.
            CheckPictures(script.MapCards, "Map card", config, errors);
            return errors;
        }

        private static void CheckPictures(IReadOnlyList<FeatureCard> cards, string kind, UiConfig config, List<string> errors)
        {
            foreach (var card in cards)
            {
                if (card == null)
                {
                    continue;
                }

                if (card.Picture.Count > config.FeaturePictureCapacity)
                {
                    errors.Add($"{kind} '{card.Title}' has {card.Picture.Count} picture parts; UiConfig featurePictureCapacity is {config.FeaturePictureCapacity}.");
                }

                // The card view holds one SnakeView.
                var snakes = 0;
                foreach (var part in card.Picture)
                {
                    snakes += part != null && part.Sprite == PictureSprite.Snake ? 1 : 0;
                }

                if (snakes > 1)
                {
                    errors.Add($"{kind} '{card.Title}' has {snakes} Snake parts; a card draws at most one.");
                }
            }
        }
    }
}
