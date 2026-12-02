using System;
using UnityEngine;

namespace EndlessHallway.Observer
{
    /// <summary>
    /// Optional external audio hook for Observer sound cues prior to Phase 3 AudioManager.
    /// </summary>
    public interface IObserverAudioBridge
    {
        void PlayObserverFootstep(Vector3 worldPosition, bool isRunning);
        void PlayObserverPageTurnVoice(Vector3 worldPosition);
        void PlayObserverBreathing(Vector3 worldPosition, float intensity01);
        void PlayObserverVanish(Vector3 worldPosition);
        void PlayObserverChase(Vector3 worldPosition);
    }

    /// <summary>
    /// Optional external handler for chase capture / fold failure resolution without rewriting GameManager.
    /// </summary>
    public interface IObserverFailureBridge
    {
        void NotifyObserverCaughtPlayer(ObserverAI observer);
    }

    /// <summary>
    /// Discrete states of the Observer finite state machine.
    /// </summary>
    public enum ObserverState
    {
        Dormant = 0,
        Watching = 1,
        Lowered = 2,
        Stalking = 3,
        Chase = 4,
        Vanish = 5
    }

    /// <summary>
    /// Snapshot describing teleport validation outcome for debugging and automated tests.
    /// </summary>
    [Serializable]
    public struct TeleportValidationResult
    {
        public bool IsValid;
        public string PatternId;
        public Vector3 CandidatePosition;
        public string RejectionReason;
    }

    /// <summary>
    /// Serializable anchor definition representing a named hallway or room observation point.
    /// </summary>
    [Serializable]
    public struct ObserverTeleportPattern
    {
        public string PatternId;
        public Vector3 Position;
        public Vector3 ForwardDirection;
        public ObserverState PreferredState;
        public int MinLoop;
    }
}
