using System;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Serialization;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Loads the event data file from Resources (Module 37) once at startup and checks it: its own rules
    /// (<see cref="EventSettings.Validate"/>) and the capacities of the event views built once with the menu
    /// (<see cref="UiConfig.ValidateEvents"/>). A missing, unreadable or invalid file throws once, naming every
    /// problem, as a broken config asset does.
    /// </summary>
    public static class EventSettingsLoader
    {
        /// <summary>The checked settings for <paramref name="config"/>; throws InvalidOperationException otherwise.</summary>
        public static EventSettings Load(UiConfig config)
        {
            var asset = Resources.Load<TextAsset>(EventsJson.ResourcePath);
            if (asset == null)
            {
                throw new InvalidOperationException($"Assets/Resources/{EventsJson.ResourcePath}.json is missing.");
            }

            EventSettings settings;
            try
            {
                settings = EventsJson.Read(asset.text);
            }
            catch (FormatException exception)
            {
                throw new InvalidOperationException($"Assets/Resources/{EventsJson.ResourcePath}.json cannot be read: {exception.Message}", exception);
            }

            var errors = new List<string>(settings.Validate());
            errors.AddRange(config.ValidateEvents(settings));
            if (errors.Count > 0)
            {
                throw new InvalidOperationException($"Assets/Resources/{EventsJson.ResourcePath}.json is invalid: {string.Join(" ", errors)}");
            }

            return settings;
        }
    }
}
