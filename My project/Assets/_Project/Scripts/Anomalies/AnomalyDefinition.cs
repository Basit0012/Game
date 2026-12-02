using System.Collections.Generic;
using UnityEngine;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// Data-driven ScriptableObject defining one of the 20 anomalies in The Endless Hallway.
    /// Development metadata stays internal and is never exposed directly to the player HUD.
    /// </summary>
    [CreateAssetMenu(fileName = "ANOM_NewDefinition", menuName = "Endless Hallway/Anomalies/Anomaly Definition")]
    public class AnomalyDefinition : ScriptableObject
    {
        [Header("Identity (Development Only)")]
        [SerializeField] private AnomalyId anomalyId = AnomalyId.None;
        [SerializeField] private string uniqueCode = "ANOM_00";
        [SerializeField] private string devDisplayName = "Unnamed Anomaly";
        [SerializeField, TextArea(2, 4)] private string documentationDescription = string.Empty;

        [Header("Progression & Spawning")]
        [SerializeField] private AnomalyDifficulty difficulty = AnomalyDifficulty.Subtle;
        [SerializeField, Range(1, 8)] private int minLoop = 1;
        [SerializeField, Range(1, 8)] private int maxLoop = 8;
        [SerializeField, Min(0.05f)] private float spawnWeight = 1.0f;
        [SerializeField, Min(0)] private int cooldownLoops = 2;
        [SerializeField] private bool isMajorNarrativeAnomaly = false;
        [SerializeField] private bool requiresCorridorEntry = true;

        [Header("Evaluation & Consequences")]
        [SerializeField] private LoopDecision correctDecision = LoopDecision.GoBack;
        [SerializeField] private FailureConsequenceTier failureConsequenceTier = FailureConsequenceTier.EarlySubtle;

        [Header("Compatibility Exclusions")]
        [SerializeField] private List<AnomalyId> incompatibleAnomalies = new List<AnomalyId>();

        public AnomalyId AnomalyId => anomalyId;
        public string UniqueCode => string.IsNullOrWhiteSpace(uniqueCode) ? name : uniqueCode;
        public string DevDisplayName => devDisplayName;
        public string DocumentationDescription => documentationDescription;
        public AnomalyDifficulty Difficulty => difficulty;
        public int MinLoop => minLoop;
        public int MaxLoop => maxLoop;
        public float SpawnWeight => spawnWeight;
        public int CooldownLoops => cooldownLoops;
        public bool IsMajorNarrativeAnomaly => isMajorNarrativeAnomaly;
        public bool RequiresCorridorEntry => requiresCorridorEntry;
        public LoopDecision CorrectDecision => correctDecision;
        public FailureConsequenceTier FailureConsequenceTier => failureConsequenceTier;
        public IReadOnlyList<AnomalyId> IncompatibleAnomalies => incompatibleAnomalies;

        public void Configure(
            AnomalyId id,
            string code,
            string displayName,
            string description,
            AnomalyDifficulty diff,
            int minLoopValue,
            int maxLoopValue,
            float weight,
            int cooldownLoopCount,
            bool majorNarrative,
            bool corridorRequired,
            FailureConsequenceTier consequenceTier,
            params AnomalyId[] exclusions)
        {
            anomalyId = id;
            uniqueCode = code;
            devDisplayName = displayName;
            documentationDescription = description;
            difficulty = diff;
            minLoop = Mathf.Clamp(minLoopValue, 1, 8);
            maxLoop = Mathf.Clamp(maxLoopValue, minLoop, 8);
            spawnWeight = Mathf.Max(0.05f, weight);
            cooldownLoops = Mathf.Max(0, cooldownLoopCount);
            isMajorNarrativeAnomaly = majorNarrative;
            requiresCorridorEntry = corridorRequired;
            correctDecision = LoopDecision.GoBack;
            failureConsequenceTier = consequenceTier;
            incompatibleAnomalies.Clear();
            if (exclusions != null)
            {
                for (int i = 0; i < exclusions.Length; i++)
                {
                    if (exclusions[i] != AnomalyId.None && exclusions[i] != id && !incompatibleAnomalies.Contains(exclusions[i]))
                    {
                        incompatibleAnomalies.Add(exclusions[i]);
                    }
                }
            }
        }
    }
}
