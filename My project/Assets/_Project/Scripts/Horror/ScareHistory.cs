using System.Collections.Generic;
using EndlessHallway.Director;
using EndlessHallway.Progression;

namespace EndlessHallway.Horror
{
    /// <summary>
    /// Remembers once-per-run and signature scares as GameSession story flags, so they survive
    /// Continue and are cleared by New Game (GameSession already clears story flags then).
    /// Without a GameSession (isolated tests) the history is kept in memory only.
    /// </summary>
    public static class ScareHistory
    {
        public const string FlagPrefix = "horror.played.";

        private static readonly HashSet<string> RuntimePlayed = new HashSet<string>();

        public static string FlagFor(ScareEvent evt) => evt == null ? null : FlagPrefix + evt.EventId;

        public static bool HasPlayed(ScareEvent evt)
        {
            if (evt == null) return false;
            string flag = FlagFor(evt);
            GameSession session = GameSession.Instance;
            if (session != null && session.HasStoryFlag(flag)) return true;
            return RuntimePlayed.Contains(flag);
        }

        public static void MarkPlayed(ScareEvent evt)
        {
            if (evt == null) return;
            string flag = FlagFor(evt);
            RuntimePlayed.Add(flag);
            GameSession.Instance?.SetStoryFlag(flag, true);
        }

        /// <summary>Clears the in-memory copy. Saved flags are cleared by GameSession on New Game.</summary>
        public static void ClearRuntime()
        {
            RuntimePlayed.Clear();
        }

        /// <summary>
        /// Re-reads saved flags after a Continue: drops in-memory entries the save does not have.
        /// </summary>
        public static void SyncFromSave()
        {
            GameSession session = GameSession.Instance;
            if (session == null) return;
            RuntimePlayed.RemoveWhere(f => !session.HasStoryFlag(f));
        }

        public static int RuntimeCount => RuntimePlayed.Count;
    }
}
