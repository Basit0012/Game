using System;
using System.Collections.Generic;
using EndlessHallway.Anomalies;

namespace EndlessHallway.Progression
{
    /// <summary>
    /// The on-disk checkpoint. One record per profile: the loop the player last reached, the
    /// failure scars the hotel carries, and story flags later chapters can set.
    /// JsonUtility friendly: public fields only, no properties or dictionaries.
    /// </summary>
    [Serializable]
    public sealed class GameSaveData
    {
        public int version;
        public string lastSavedUtc;
        public int saveCount;

        public int loop = 1;
        public int totalFailures;
        public int recentFailedLoops;
        public int totalCorrectDecisions;
        public bool fourFingerBruise;
        public bool twelvePins;
        public bool secondSubject;
        public bool atticReady;

        public float playTimeSeconds;
        public List<string> storyFlags = new List<string>();

        public static GameSaveData FromSnapshot(LoopProgressSnapshot snapshot)
        {
            var data = new GameSaveData();
            data.ApplySnapshot(snapshot);
            return data;
        }

        public void ApplySnapshot(LoopProgressSnapshot snapshot)
        {
            loop = snapshot.Loop;
            totalFailures = snapshot.TotalFailures;
            recentFailedLoops = snapshot.RecentFailedLoops;
            totalCorrectDecisions = snapshot.TotalCorrectDecisions;
            fourFingerBruise = snapshot.FourFingerBruise;
            twelvePins = snapshot.TwelvePins;
            secondSubject = snapshot.SecondSubject;
            atticReady = snapshot.AtticReady;
        }

        public LoopProgressSnapshot ToSnapshot()
        {
            return new LoopProgressSnapshot
            {
                Loop = loop,
                TotalFailures = totalFailures,
                RecentFailedLoops = recentFailedLoops,
                TotalCorrectDecisions = totalCorrectDecisions,
                FourFingerBruise = fourFingerBruise,
                TwelvePins = twelvePins,
                SecondSubject = secondSubject,
                AtticReady = atticReady
            };
        }

        public bool HasFlag(string flag)
        {
            return !string.IsNullOrEmpty(flag) && storyFlags != null && storyFlags.Contains(flag);
        }

        public void SetFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return;
            storyFlags ??= new List<string>();
            if (!storyFlags.Contains(flag)) storyFlags.Add(flag);
        }

        /// <summary>Clamps values a hand-edited or damaged file could put out of range.</summary>
        public void Sanitize()
        {
            loop = Math.Clamp(loop, 1, LoopManager.MaxLoops);
            totalFailures = Math.Max(0, totalFailures);
            recentFailedLoops = Math.Max(0, recentFailedLoops);
            totalCorrectDecisions = Math.Max(0, totalCorrectDecisions);
            if (float.IsNaN(playTimeSeconds) || playTimeSeconds < 0f) playTimeSeconds = 0f;
            storyFlags ??= new List<string>();
            storyFlags.RemoveAll(string.IsNullOrEmpty);
        }
    }
}
