using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Outcome of <see cref="LevelDraft.TryBuild"/>: a LevelData when the draft is
    /// structurally sound, otherwise the structural problems, each naming its
    /// element. Validator errors are not part of it.
    /// </summary>
    public sealed class BuildResult
    {
        /// <summary>The built level, or null when <see cref="Problems"/> is not empty.</summary>
        public LevelData Level { get; }

        /// <summary>Structural problems; empty on success.</summary>
        public IReadOnlyList<string> Problems { get; }

        /// <summary>True when a level was built.</summary>
        public bool Succeeded => Level != null;

        private BuildResult(LevelData level, IReadOnlyList<string> problems)
        {
            Level = level;
            Problems = problems;
        }

        internal static BuildResult Success(LevelData level) => new BuildResult(level, Array.Empty<string>());

        internal static BuildResult Failure(List<string> problems) => new BuildResult(null, problems.AsReadOnly());
    }
}
