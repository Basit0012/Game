using UnityEngine;

namespace EndlessHallway.Director
{
    /// <summary>
    /// Optional integration bridge for loop progression state (LoopManager).
    /// </summary>
    public interface ILoopContextProvider
    {
        int CurrentLoop { get; }
        int RecentFailedLoops { get; }
        bool IsPlayerInCorridor { get; }
    }

    /// <summary>
    /// Optional integration bridge for horror audio stingers and silence drops (AudioManager).
    /// </summary>
    public interface IAudioDirectorBridge
    {
        void PlayScareAudio(ScareEvent scareEvent);
        void TriggerSilenceDrop(float durationSeconds);
    }

    /// <summary>
    /// Optional integration bridge for anomaly dispatch (AnomalyManager).
    /// </summary>
    public interface IAnomalyDirectorBridge
    {
        bool HasActiveAnomaly { get; }
        bool ExecuteAnomalyScare(ScareEvent scareEvent);
    }

    /// <summary>
    /// Optional integration bridge for global game state and accessibility/difficulty intensity (GameManager).
    /// </summary>
    public interface IGameDirectorBridge
    {
        bool IsGameplayPaused { get; }
        float ScareIntensityMultiplier { get; }
    }

    /// <summary>
    /// Optional integration bridge for future Observer AI gaze and spawn triggers.
    /// </summary>
    public interface IObserverDirectorBridge
    {
        bool IsPlayerLookingAtObserver { get; }
        bool CanSpawnObserver { get; }
        bool TriggerObserverAppearance(ScareEvent scareEvent);
        bool TriggerFullChase(ScareEvent scareEvent);
    }

    /// <summary>
    /// Optional integration bridge for future LightingController darkness queries and flicker/blackout effects.
    /// </summary>
    public interface ILightingDirectorBridge
    {
        float GetNormalizedDarknessAt(Vector3 worldPosition);
        bool TriggerLightingEvent(ScareEvent scareEvent);
    }
}
