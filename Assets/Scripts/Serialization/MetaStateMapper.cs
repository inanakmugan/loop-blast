using System;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Platform;
using UnityEngine;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// Converts between <see cref="MetaState"/> and its JSON form (Module 31).
    /// Reading fills every missing key with the new player's value, taken from
    /// <see cref="MetaState.New"/>, so a save written before a field existed
    /// still loads. Data that cannot be a valid state (a format newer than this
    /// build, more boosters than exist, counts the Meta types reject) throws
    /// <see cref="FormatException"/> or the Meta type's ArgumentException; the
    /// save store turns either into a fresh state.
    /// Module 35: format 2 adds the tutorial flags. A format 1 save reads with
    /// every level passed counted as seen, and every read state carries the
    /// current format, so the next save writes format 2 and migrates once.
    /// Module 47: the profile (name, avatar choice) and each event's best points are new keys of format 2; a save
    /// without them reads the default name, no avatar choice and a best equal to the current points.
    /// </summary>
    public static class MetaStateMapper
    {
        /// <summary>Initial value of every int field of the DTOs: the key was absent.</summary>
        public const int MissingValue = int.MinValue;

        /// <summary>
        /// Initial value of every long field of the DTOs: the key was absent. One above
        /// long.MinValue, which is <see cref="DailyRewards.NeverClaimed"/>, a real value.
        /// </summary>
        public const long MissingTicks = long.MinValue + 1;

        /// <summary>Compact JSON of <paramref name="state"/>.</summary>
        public static string Write(MetaState state) => JsonUtility.ToJson(ToDto(state));

        /// <summary>
        /// The state in <paramref name="json"/>, missing keys filled for <paramref name="config"/>,
        /// <paramref name="tiers"/> and <paramref name="nowUtc"/>. Throws on text that is not a valid save.
        /// </summary>
        public static MetaState Read(string json, MetaConfig config, LevelTierTable tiers, DateTime nowUtc)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException("The save is empty.");
            }

            var dto = JsonUtility.FromJson<MetaStateDto>(json);
            if (dto == null)
            {
                throw new FormatException("The save is not a JSON object.");
            }

            return FromDto(dto, config, tiers, nowUtc);
        }

        /// <summary>The DTO of <paramref name="state"/>.</summary>
        public static MetaStateDto ToDto(MetaState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var records = new LevelRecordDto[state.Progression.Records.Count];
            for (var i = 0; i < records.Length; i++)
            {
                var record = state.Progression.Records[i];
                records[i] = new LevelRecordDto { attempts = record.Attempts, wins = record.Wins, bestTicks = record.BestTicks };
            }

            var events = new EventProgressDto[state.Events.Count];
            for (var i = 0; i < events.Length; i++)
            {
                var item = state.Events[i];
                events[i] = new EventProgressDto
                {
                    eventId = item.EventId,
                    points = item.Points,
                    freeTiersPaid = item.FreeTiersPaid,
                    paidTiersPaid = item.PaidTiersPaid,
                    hasPaidTrack = item.HasPaidTrack,
                    bestPoints = item.BestPoints
                };
            }

            var counts = new int[BoosterIds.Count];
            var intro = new bool[BoosterIds.Count];
            for (var i = 0; i < BoosterIds.Count; i++)
            {
                counts[i] = state.Boosters.Counts[i];
                intro[i] = state.Boosters.IntroClaimed[i];
            }

            return new MetaStateDto
            {
                formatVersion = state.FormatVersion,
                coins = state.Wallet.Coins,
                hearts = new HeartsDto
                {
                    count = state.Hearts.Count,
                    regenAnchorTicks = state.Hearts.RegenAnchorUtc.Ticks,
                    unlimitedUntilTicks = state.Hearts.UnlimitedUntilUtc.Ticks
                },
                boosters = new BoostersDto { counts = counts, introClaimed = intro },
                progression = new ProgressionDto { highestCompleted = state.Progression.HighestCompleted, records = records },
                continues = new ContinuesDto
                {
                    isFreeContinueUsed = state.Continues.IsFreeContinueUsed,
                    paidThisAttempt = state.Continues.PaidThisAttempt
                },
                daily = new DailyDto
                {
                    claimedDays = state.Daily.ClaimedDays,
                    calendarIndex = state.Daily.CalendarIndex,
                    lastClaimDay = state.Daily.LastClaimDay,
                    lastShownDay = state.Daily.LastShownDay
                },
                events = events,
                pendingAttempt = state.PendingAttempt,
                tutorials = TutorialsToDto(state.Tutorials),
                profile = new ProfileDto { name = state.Profile.Name, avatar = state.Profile.AvatarChoice }
            };
        }

        private static TutorialsDto TutorialsToDto(TutorialFlags flags)
        {
            var levels = new int[flags.StepLevels.Count];
            var done = new int[flags.StepsDoneCounts.Count];
            for (var i = 0; i < levels.Length; i++)
            {
                levels[i] = flags.StepLevels[i];
                done[i] = flags.StepsDoneCounts[i];
            }

            var seen = flags.SeenFeatures();
            var names = new string[seen.Count];
            for (var i = 0; i < names.Length; i++)
            {
                names[i] = seen[i].ToString();
            }

            var boosters = new bool[BoosterIds.Count];
            for (var i = 0; i < boosters.Length; i++)
            {
                boosters[i] = flags.BoosterCardsSeen[i];
            }

            return new TutorialsDto
            {
                stepLevels = levels,
                stepsDone = done,
                featureCardsSeen = names,
                boosterCardsSeen = boosters,
                seenThroughLevel = flags.SeenThroughLevel,
                slotsFullStepSeen = flags.IsSlotsFullStepFlagSet
            };
        }

        // Format 1 predates the flags: every level already passed counts as seen, so an existing player is not shown
        // old cards (Module 35). Format 2 reads its flags; absent keys are a new player's.
        private static TutorialFlags Tutorials(TutorialsDto dto, int version, Progression progression)
        {
            if (version == MetaState.FormatVersionBeforeTutorials)
            {
                return TutorialFlags.None.WithSeenThroughLevel(progression.HighestCompleted);
            }

            var source = dto ?? new TutorialsDto();
            var features = new List<Feature>();
            foreach (var name in source.featureCardsSeen ?? new string[0])
            {
                if (!Enum.TryParse(name, false, out Feature feature) || !Enum.IsDefined(typeof(Feature), feature) || int.TryParse(name, out _))
                {
                    throw new FormatException($"The save names an unknown feature card '{name}'.");
                }

                features.Add(feature);
            }

            var savedBoosters = source.boosterCardsSeen ?? new bool[0];
            if (savedBoosters.Length > BoosterIds.Count)
            {
                throw new FormatException($"The save lists more than {BoosterIds.Count} booster cards.");
            }

            var boosters = new bool[BoosterIds.Count];
            for (var i = 0; i < savedBoosters.Length; i++)
            {
                boosters[i] = savedBoosters[i];
            }

            return new TutorialFlags(source.stepLevels ?? new int[0], source.stepsDone ?? new int[0], features, boosters,
                Or(source.seenThroughLevel, 0), source.slotsFullStepSeen);
        }

        /// <summary>The state of <paramref name="dto"/>; see <see cref="Read"/>.</summary>
        public static MetaState FromDto(MetaStateDto dto, MetaConfig config, LevelTierTable tiers, DateTime nowUtc)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            var fresh = MetaState.New(config, tiers, nowUtc);
            var version = Or(dto.formatVersion, MetaState.CurrentFormatVersion);
            if (version < 1 || version > MetaState.CurrentFormatVersion)
            {
                throw new FormatException($"Save format {version} is not readable by this build (format {MetaState.CurrentFormatVersion}).");
            }

            var wallet = new Wallet(Or(dto.coins, fresh.Wallet.Coins));
            var heartsDto = dto.hearts ?? new HeartsDto();
            var hearts = new Hearts(
                Or(heartsDto.count, fresh.Hearts.Count),
                Utc(heartsDto.regenAnchorTicks, fresh.Hearts.RegenAnchorUtc),
                Utc(heartsDto.unlimitedUntilTicks, fresh.Hearts.UnlimitedUntilUtc));

            var continuesDto = dto.continues ?? new ContinuesDto();
            var continues = new ContinueTracker(continuesDto.isFreeContinueUsed, Or(continuesDto.paidThisAttempt, fresh.Continues.PaidThisAttempt));

            var dailyDto = dto.daily ?? new DailyDto();
            var daily = new DailyRewards(
                Or(dailyDto.claimedDays, fresh.Daily.ClaimedDays),
                Or(dailyDto.calendarIndex, fresh.Daily.CalendarIndex),
                dailyDto.lastClaimDay == MissingTicks ? fresh.Daily.LastClaimDay : dailyDto.lastClaimDay,
                dailyDto.lastShownDay == MissingTicks ? fresh.Daily.LastShownDay : dailyDto.lastShownDay);

            // Read in any readable format, the state is the current format from here on: the next save writes it, so a
            // migration runs once (Module 35).
            var progression = Progression(dto.progression, fresh.Progression);
            return new MetaState(MetaState.CurrentFormatVersion, wallet, hearts, Boosters(dto.boosters, fresh.Boosters), progression,
                continues, daily, Events(dto.events), Or(dto.pendingAttempt, MetaState.NoPendingAttempt),
                Tutorials(dto.tutorials, version, progression), Profile(dto.profile, config));
        }

        // Module 47: absent keys are a new player's profile (the default name, no avatar picked), so the format stays 2.
        // A saved name is cleaned again; nothing usable left reads as the default name. A choice below "none" cannot be
        // a state; one past the kit's avatars is kept and the menus show the name's avatar for it.
        private static PlayerProfile Profile(ProfileDto dto, MetaConfig config)
        {
            var source = dto ?? new ProfileDto();
            var avatar = Or(source.avatar, PlayerProfile.NoAvatarChoice);
            if (avatar < PlayerProfile.NoAvatarChoice)
            {
                throw new FormatException($"The save's avatar choice {avatar} is not an avatar.");
            }

            return new PlayerProfile(PlayerName.OrDefault(source.name, config.DefaultPlayerName, config.PlayerNameMaxLength), avatar);
        }

        // Short arrays (a save from before a booster existed) take the new player's values; longer ones cannot be read.
        private static BoosterInventory Boosters(BoostersDto dto, BoosterInventory fresh)
        {
            var source = dto ?? new BoostersDto();
            var savedCounts = source.counts ?? new int[0];
            var savedIntro = source.introClaimed ?? new bool[0];
            if (savedCounts.Length > BoosterIds.Count || savedIntro.Length > BoosterIds.Count)
            {
                throw new FormatException($"The save lists more than {BoosterIds.Count} boosters.");
            }

            var counts = new int[BoosterIds.Count];
            var intro = new bool[BoosterIds.Count];
            for (var i = 0; i < BoosterIds.Count; i++)
            {
                counts[i] = i < savedCounts.Length ? Or(savedCounts[i], fresh.Counts[i]) : fresh.Counts[i];
                intro[i] = i < savedIntro.Length ? savedIntro[i] : fresh.IntroClaimed[i];
            }

            return new BoosterInventory(counts, intro);
        }

        // No records at all reads as a new player; any other length is kept and MetaSession resizes it to the campaign.
        private static Progression Progression(ProgressionDto dto, Progression fresh)
        {
            var source = dto ?? new ProgressionDto();
            var saved = source.records ?? new LevelRecordDto[0];
            if (saved.Length == 0)
            {
                return new Progression(Or(source.highestCompleted, fresh.HighestCompleted), fresh.Records);
            }

            var records = new LevelRecord[saved.Length];
            for (var i = 0; i < records.Length; i++)
            {
                var item = saved[i] ?? new LevelRecordDto();
                records[i] = new LevelRecord(Or(item.attempts, 0), Or(item.wins, 0), Or(item.bestTicks, LevelRecord.NoBestTicks));
            }

            return new Progression(Or(source.highestCompleted, fresh.HighestCompleted), records);
        }

        private static EventProgress[] Events(EventProgressDto[] dtos)
        {
            var source = dtos ?? new EventProgressDto[0];
            var events = new EventProgress[source.Length];
            for (var i = 0; i < events.Length; i++)
            {
                var item = source[i] ?? throw new FormatException($"Event progress {i} is empty.");
                // Module 47: a save from before the best was kept starts it at the current points.
                var points = Or(item.points, 0);
                events[i] = new EventProgress(item.eventId, points, Or(item.freeTiersPaid, 0), Or(item.paidTiersPaid, 0), item.hasPaidTrack,
                    Or(item.bestPoints, points));
            }

            return events;
        }

        private static int Or(int value, int fallback) => value == MissingValue ? fallback : value;

        private static DateTime Utc(long ticks, DateTime fallback)
        {
            if (ticks == MissingTicks)
            {
                return fallback;
            }

            if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
            {
                throw new FormatException($"Time {ticks} is outside the DateTime range.");
            }

            return new DateTime(ticks, DateTimeKind.Utc);
        }
    }
}
