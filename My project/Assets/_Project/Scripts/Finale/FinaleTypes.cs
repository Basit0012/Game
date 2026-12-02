using System;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Explicit Phase 6 finale progression. The attic remains sealed until Loop 8 is cleared,
    /// then advances through the staircase, attic discoveries, Observer reveal, and ending choice.
    /// </summary>
    public enum FinaleStage
    {
        Locked = 0,
        AtticUnlocked = 1,
        StaircaseClimb = 2,
        AtticEntered = 3,
        PortraitExamined = 4,
        LedgerRead = 5,
        ObserverApproach = 6,
        FaceRevealed = 7,
        EndingChoice = 8,
        Acceptance = 9,
        Erosion = 10,
        Epilogue = 11,
        Complete = 12
    }

    /// <summary>
    /// The two canonical finale endings. Acceptance burns the ledger and lets Daniel rest.
    /// Erosion leaves him in the attic and returns the hotel to Loop 1 with an extra pin.
    /// </summary>
    public enum FinaleEnding
    {
        None = 0,
        Acceptance = 1,
        Erosion = 2
    }

    /// <summary>
    /// Interaction roles used by the attic portrait, lantern, ending plaques, and apartment door.
    /// </summary>
    public enum FinaleInteractionKind
    {
        Portrait = 0,
        Lantern = 1,
        BurnLedger = 2,
        LeaveHim = 3,
        EpilogueDoor = 4
    }

    /// <summary>
    /// JSON persisted finale state. This is intentionally small and versioned so Phase 7 can
    /// extend it without breaking existing player saves.
    /// </summary>
    [Serializable]
    public class FinaleSaveData
    {
        public int version = FinaleSaveSystem.CurrentVersion;
        public bool atticUnlocked;
        public bool atticEntered;
        public bool portraitExamined;
        public bool ledgerRead;
        public bool faceRevealed;
        public bool epilogueSeen;
        public bool returnedToLoopOne;
        public bool acceptanceSeen;
        public bool erosionSeen;
        public string lastEnding = "None";
        public int lastSavedLoop = 1;
        public int saveCount;
        public string lastSavedUtc = string.Empty;

        public bool HasSeenEnding(FinaleEnding ending)
        {
            return ending == FinaleEnding.Acceptance ? acceptanceSeen : erosionSeen;
        }
    }
}
