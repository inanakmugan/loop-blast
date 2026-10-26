using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>Outcome of <see cref="QueueGenerator.Generate"/>: queue columns for <see cref="QueueTools.SetColumns"/>, or why there are none.</summary>
    public sealed class QueueGeneratorResult
    {
        /// <summary>Generated columns, front first; empty on failure.</summary>
        public IReadOnlyList<IReadOnlyList<DraftShooter>> Columns { get; }

        /// <summary>Why generation failed; null on success.</summary>
        public string Error { get; }

        /// <summary>True when <see cref="Columns"/> holds the queue.</summary>
        public bool Succeeded => Error == null;

        private QueueGeneratorResult(IReadOnlyList<IReadOnlyList<DraftShooter>> columns, string error)
        {
            Columns = columns;
            Error = error;
        }

        internal static QueueGeneratorResult Success(List<List<DraftShooter>> columns)
        {
            var readOnly = new IReadOnlyList<DraftShooter>[columns.Count];
            for (var c = 0; c < columns.Count; c++)
            {
                readOnly[c] = columns[c].AsReadOnly();
            }

            return new QueueGeneratorResult(Array.AsReadOnly(readOnly), null);
        }

        internal static QueueGeneratorResult Failure(string error) =>
            new QueueGeneratorResult(Array.Empty<IReadOnlyList<DraftShooter>>(), error);
    }
}
