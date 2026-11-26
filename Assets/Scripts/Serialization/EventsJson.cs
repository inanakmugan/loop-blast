using System;
using System.Globalization;
using LoopBlast.Meta;
using UnityEngine;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// Reads the event data file into <see cref="EventSettings"/> (Module 37). Text that is not the file (empty, not
    /// JSON, another format, an unknown enum name, a start date that is not an ISO 8601 UTC time, a missing star
    /// count, including the pre-D71 names keysPerWin and keys) throws
    /// <see cref="FormatException"/> naming the entry; whether the content makes sense is
    /// <see cref="EventSettings.Validate"/>'s job.
    /// </summary>
    public static class EventsJson
    {
        /// <summary>The format this build reads.</summary>
        public const int FormatVersion = 1;

        /// <summary>The file under Resources, without extension.</summary>
        public const string ResourcePath = "Events/events";

        /// <summary>Initial value of the DTOs' required int fields: the file left the field out.</summary>
        public const int MissingValue = int.MinValue;

        /// <summary>The settings in <paramref name="json"/>; throws <see cref="FormatException"/> on text that is not the file.</summary>
        public static EventSettings Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException("The event file is empty.");
            }

            EventsDto dto;
            try
            {
                dto = JsonUtility.FromJson<EventsDto>(json);
            }
            catch (ArgumentException exception)
            {
                // JsonUtility reports text that is not JSON this way; the loader names the file for a FormatException.
                throw new FormatException($"The event file is not JSON: {exception.Message}", exception);
            }

            if (dto == null)
            {
                throw new FormatException("The event file is not a JSON object.");
            }

            if (dto.formatVersion != FormatVersion)
            {
                throw new FormatException($"Event file format {dto.formatVersion} is not readable by this build (format {FormatVersion}).");
            }

            var streak = dto.winStreak ?? throw new FormatException("The event file has no winStreak.");
            var pass = dto.pixelPass ?? throw new FormatException("The event file has no pixelPass.");
            var checkpointDtos = streak.checkpoints ?? new StreakCheckpointDto[0];
            var checkpoints = new EventTierSpec[checkpointDtos.Length];
            for (var i = 0; i < checkpoints.Length; i++)
            {
                var item = checkpointDtos[i] ?? throw new FormatException($"Win Streak checkpoint {i + 1} is empty.");
                checkpoints[i] = new EventTierSpec(item.wins, Rewards(item.rewards, $"Win Streak checkpoint {i + 1}"), null);
            }

            var tierDtos = pass.tiers ?? new PassTierDto[0];
            var tiers = new EventTierSpec[tierDtos.Length];
            for (var i = 0; i < tiers.Length; i++)
            {
                var item = tierDtos[i] ?? throw new FormatException($"Pixel Pass tier {i + 1} is empty.");
                var stars = Present(item.stars, $"Pixel Pass tier {i + 1} has no stars (the field was keys before D71).");
                tiers[i] = new EventTierSpec(stars, Rewards(item.free, $"Pixel Pass tier {i + 1} free"),
                    Rewards(item.paid, $"Pixel Pass tier {i + 1} paid"));
            }

            var perWin = pass.starsPerWin ?? new StarsPerWinDto();
            const string perWinMissing = "pixelPass.starsPerWin.{0} is missing (the field was keysPerWin before D71).";
            return new EventSettings(streak.id, checkpoints, pass.idPrefix, Date(pass.seasonStartUtc), pass.seasonDays,
                new[]
                {
                    Present(perWin.normal, string.Format(CultureInfo.InvariantCulture, perWinMissing, nameof(perWin.normal))),
                    Present(perWin.hard, string.Format(CultureInfo.InvariantCulture, perWinMissing, nameof(perWin.hard))),
                    Present(perWin.veryHard, string.Format(CultureInfo.InvariantCulture, perWinMissing, nameof(perWin.veryHard)))
                }, tiers);
        }

        // A field the file left out keeps the DTO's MissingValue.
        private static int Present(int value, string message) => value == MissingValue ? throw new FormatException(message) : value;

        private static RewardSpec[] Rewards(RewardDto[] dtos, string where)
        {
            var source = dtos ?? new RewardDto[0];
            var rewards = new RewardSpec[source.Length];
            for (var i = 0; i < rewards.Length; i++)
            {
                var item = source[i] ?? throw new FormatException($"{where} reward {i + 1} is empty.");
                var kind = Parse<RewardKind>(item.kind, $"{where} reward {i + 1} kind");
                var booster = kind == RewardKind.Booster ? Parse<BoosterId>(item.booster, $"{where} reward {i + 1} booster") : BoosterId.AddTray;
                rewards[i] = new RewardSpec(kind, item.amount, booster);
            }

            return rewards;
        }

        private static DateTime Date(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || !text.EndsWith("Z", StringComparison.Ordinal)
                || !DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                    out var value))
            {
                throw new FormatException($"The Pixel Pass seasonStartUtc '{text}' is not an ISO 8601 UTC time such as 2026-11-02T00:00:00Z.");
            }

            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        private static T Parse<T>(string name, string what) where T : struct
        {
            if (string.IsNullOrWhiteSpace(name) || char.IsDigit(name[0]) || name[0] == '-'
                || !Enum.TryParse(name, false, out T value) || !Enum.IsDefined(typeof(T), value))
            {
                throw new FormatException($"The {what} '{name}' is not one of {string.Join(", ", Enum.GetNames(typeof(T)))}.");
            }

            return value;
        }
    }
}
