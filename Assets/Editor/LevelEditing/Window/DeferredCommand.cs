using System;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// One command a window queued in OnGUI to run on its next update, where
    /// dialogs, scene changes and entering Play mode are safe. It is handed out
    /// exactly once, and it belongs to the moment it was queued: the window
    /// clears it before a domain reload, on enable and on every Play mode change,
    /// so a stale Play or Open can never run again later.
    /// </summary>
    public sealed class DeferredCommand
    {
        private Action command;

        /// <summary>True while a command waits to run.</summary>
        public bool IsPending => command != null;

        /// <summary>Queues <paramref name="next"/>, replacing any command still waiting.</summary>
        public void Set(Action next) => command = next ?? throw new ArgumentNullException(nameof(next));

        /// <summary>The waiting command, removed from the holder before it is returned; null when there is none.</summary>
        public Action Take()
        {
            var next = command;
            command = null;
            return next;
        }

        /// <summary>Drops the waiting command without running it.</summary>
        public void Clear() => command = null;
    }
}
