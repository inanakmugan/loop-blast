using System;
using LoopBlast.Core;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// How the queue is split, mirroring the level editor's queue generator
    /// profiles (the generator lives in the Editor assembly, which this one
    /// cannot reference).
    /// </summary>
    public enum QueueProfile
    {
        /// <summary>Shooters of 10 to 50.</summary>
        Mixed,

        /// <summary>Shooters of 10 and 20.</summary>
        ManySmall,

        /// <summary>Shooters of 40 and 50.</summary>
        FewLarge
    }

    /// <summary>What a level needs besides its Board: id, name, Queue settings, Trays and Slots. Immutable.</summary>
    public sealed class QueueRequest
    {
        /// <summary>Level id (file name).</summary>
        public string Id { get; }

        /// <summary>Display name.</summary>
        public string Name { get; }

        /// <summary>Queue profile.</summary>
        public QueueProfile Profile { get; }

        /// <summary>Queue seed.</summary>
        public int Seed { get; }

        /// <summary>Queue columns.</summary>
        public int ColumnCount { get; }

        /// <summary>Tray total.</summary>
        public int TrayCount { get; }

        /// <summary>Slot count.</summary>
        public int SlotCount { get; }

        /// <summary>Share of the Shooters outside the front row that are hidden, in percent.</summary>
        public int HiddenPercent { get; }

        /// <summary>Linked pairs of same-row neighbours.</summary>
        public int LinkCount { get; }

        /// <summary>Creates the request.</summary>
        public QueueRequest(string id, string name, QueueProfile profile, int seed, int columnCount, int trayCount, int slotCount, int hiddenPercent = 0, int linkCount = 0)
        {
            HiddenPercent = hiddenPercent;
            LinkCount = linkCount;
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Profile = profile;
            Seed = seed;
            ColumnCount = columnCount;
            TrayCount = trayCount;
            SlotCount = slotCount;
        }
    }

    /// <summary>A built level, or why the Queue could not be built. Immutable.</summary>
    public sealed class QueueBuildResult
    {
        /// <summary>The level; null on failure.</summary>
        public LevelData Level { get; }

        /// <summary>Why no level was built; null on success.</summary>
        public string Error { get; }

        /// <summary>True when <see cref="Level"/> is set.</summary>
        public bool Succeeded => Level != null;

        private QueueBuildResult(LevelData level, string error)
        {
            Level = level;
            Error = error;
        }

        /// <summary>A built level.</summary>
        public static QueueBuildResult Success(LevelData level) => new QueueBuildResult(level ?? throw new ArgumentNullException(nameof(level)), null);

        /// <summary>A failure with its reason.</summary>
        public static QueueBuildResult Failure(string error) => new QueueBuildResult(null, error ?? throw new ArgumentNullException(nameof(error)));
    }

    /// <summary>
    /// Builds a level (Board plus Queue) from a converted Board. The Editor
    /// implements it on the level editor's QueueGenerator, so a converted level
    /// gets exactly the Queue the editor would generate; tests supply their own.
    /// Must be deterministic: the same Board and request give the same level.
    /// </summary>
    public interface IQueueBuilder
    {
        /// <summary>Builds the level, or says why it cannot.</summary>
        QueueBuildResult Build(CubeBoard board, QueueRequest request);
    }
}
