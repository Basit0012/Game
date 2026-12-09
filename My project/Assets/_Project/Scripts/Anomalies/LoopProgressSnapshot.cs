using System;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// Everything LoopManager needs to rebuild a loop checkpoint: where the player is in the
    /// eight-loop run and which failure scars the hotel is still carrying.
    /// </summary>
    [Serializable]
    public struct LoopProgressSnapshot
    {
        public int Loop;
        public int TotalFailures;
        public int RecentFailedLoops;
        public int TotalCorrectDecisions;
        public bool FourFingerBruise;
        public bool TwelvePins;
        public bool SecondSubject;
        public bool AtticReady;

        public bool IsFreshRun => Loop <= 1 && TotalFailures == 0 && TotalCorrectDecisions == 0 && !AtticReady;
    }
}
