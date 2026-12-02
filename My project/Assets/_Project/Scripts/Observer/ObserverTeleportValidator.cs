using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace EndlessHallway.Observer
{
    /// <summary>
    /// Validates candidate Observer teleport patterns against loop uniqueness,
    /// camera visibility exclusion, NavMesh/floor grounding, and physical obstacle clearance.
    /// </summary>
    public sealed class ObserverTeleportValidator
    {
        private readonly HashSet<string> _usedPatternsInLoop = new HashSet<string>();
        private readonly Collider[] _overlapBuffer = new Collider[16];
        private int _trackedLoop = 1;
        private Vector3 _lastTeleportPosition;
        private string _lastPatternId = "None";
        private bool _hasTeleportedThisLoop;

        public int TrackedLoop => _trackedLoop;
        public Vector3 LastTeleportPosition => _lastTeleportPosition;
        public string LastPatternId => _lastPatternId;
        public int UsedTeleportCountThisLoop => _usedPatternsInLoop.Count;
        public IReadOnlyCollection<string> UsedPatternsThisLoop => _usedPatternsInLoop;

        public void SyncLoop(int loopNumber)
        {
            int normalizedLoop = Mathf.Max(1, loopNumber);
            if (normalizedLoop != _trackedLoop)
            {
                ResetLoopHistory(normalizedLoop);
            }
        }

        public void ResetLoopHistory(int newLoop = 1)
        {
            _trackedLoop = Mathf.Max(1, newLoop);
            _usedPatternsInLoop.Clear();
            _hasTeleportedThisLoop = false;
        }

        public bool HasUsedPatternInCurrentLoop(string patternId)
        {
            return !string.IsNullOrWhiteSpace(patternId) && _usedPatternsInLoop.Contains(patternId);
        }

        public void MarkPatternUsed(string patternId, Vector3 acceptedPosition)
        {
            if (!string.IsNullOrWhiteSpace(patternId))
            {
                _usedPatternsInLoop.Add(patternId);
                _lastPatternId = patternId;
            }
            _lastTeleportPosition = acceptedPosition;
            _hasTeleportedThisLoop = true;
        }

        /// <summary>
        /// Evaluates a single teleport pattern and resolves a safe snapped floor position when valid.
        /// </summary>
        public TeleportValidationResult ValidateCandidate(
            ObserverTeleportPattern candidate,
            int currentLoop,
            Camera playerCamera,
            Transform playerTransform,
            Transform observerTransform,
            ObserverVisionDetector visionDetector,
            ObserverConfig config,
            bool enforcePlayerDistance = true,
            bool enforceVisibilityExclusion = true)
        {
            SyncLoop(currentLoop);

            string id = string.IsNullOrWhiteSpace(candidate.PatternId)
                ? $"Pattern_{Mathf.RoundToInt(candidate.Position.x)}_{Mathf.RoundToInt(candidate.Position.z)}"
                : candidate.PatternId;

            if (config == null)
            {
                return Reject(id, candidate.Position, "MissingConfig");
            }

            if (currentLoop < candidate.MinLoop)
            {
                return Reject(id, candidate.Position, "LoopTooLow");
            }

            if (_usedPatternsInLoop.Contains(id))
            {
                return Reject(id, candidate.Position, "PatternAlreadyUsedThisLoop");
            }

            if (enforcePlayerDistance && playerTransform != null)
            {
                float dist = Vector3.Distance(candidate.Position, playerTransform.position);
                if (dist < config.MinTeleportDistanceFromPlayerMeters)
                {
                    return Reject(id, candidate.Position, "TooCloseToPlayer");
                }
                if (dist > config.MaxTeleportDistanceFromPlayerMeters)
                {
                    return Reject(id, candidate.Position, "TooFarFromPlayer");
                }
            }

            if (_hasTeleportedThisLoop &&
                Vector3.Distance(candidate.Position, _lastTeleportPosition) < config.MinDistanceBetweenDistinctTeleportsMeters)
            {
                return Reject(id, candidate.Position, "PatternTooCloseToLastTeleport");
            }

            if (!TryResolveFloorOrNavMesh(candidate.Position, config, out Vector3 snappedPosition, out string groundFailure))
            {
                return Reject(id, candidate.Position, groundFailure);
            }

            if (!HasPhysicalClearance(snappedPosition, playerTransform, observerTransform, config))
            {
                return Reject(id, snappedPosition, "ObstructedByGeometry");
            }

            if (enforceVisibilityExclusion &&
                visionDetector != null &&
                visionDetector.IsCandidatePositionVisibleToPlayer(snappedPosition, playerCamera, playerTransform, observerTransform, config))
            {
                return Reject(id, snappedPosition, "VisibleToPlayer");
            }

            return new TeleportValidationResult
            {
                IsValid = true,
                PatternId = id,
                CandidatePosition = snappedPosition,
                RejectionReason = string.Empty
            };
        }

        private static bool TryResolveFloorOrNavMesh(Vector3 rawPos, ObserverConfig config, out Vector3 snappedPos, out string failureReason)
        {
            if (config.UseNavMeshWhenAvailable &&
                NavMesh.SamplePosition(rawPos, out NavMeshHit navHit, config.NavMeshSampleRadiusMeters, NavMesh.AllAreas))
            {
                snappedPos = navHit.position;
                failureReason = string.Empty;
                return true;
            }

            Vector3 rayOrigin = rawPos + Vector3.up * 0.5f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit floorHit, config.FloorSnapDistanceMeters + 0.5f, config.ObstacleCollisionMask, QueryTriggerInteraction.Ignore))
            {
                snappedPos = floorHit.point;
                failureReason = string.Empty;
                return true;
            }

            snappedPos = rawPos;
            failureReason = "NoValidFloor";
            return false;
        }

        private bool HasPhysicalClearance(Vector3 floorPosition, Transform playerTransform, Transform observerTransform, ObserverConfig config)
        {
            float r = config.BodyRadiusMeters;
            float h = Mathf.Max(config.BodyHeightMeters, r * 2.2f);
            Vector3 bottom = floorPosition + Vector3.up * (r + 0.14f);
            Vector3 top = floorPosition + Vector3.up * (h - r);

            int count = Physics.OverlapCapsuleNonAlloc(
                bottom,
                top,
                r,
                _overlapBuffer,
                config.ObstacleCollisionMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null)
                {
                    continue;
                }

                Transform tr = col.transform;
                if (observerTransform != null && tr.IsChildOf(observerTransform))
                {
                    continue;
                }
                if (playerTransform != null && tr.IsChildOf(playerTransform))
                {
                    continue;
                }

                // Ignore flat floor surfaces sitting cleanly beneath the capsule base
                if (col.bounds.max.y <= floorPosition.y + 0.12f)
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        private static TeleportValidationResult Reject(string id, Vector3 pos, string reason)
        {
            return new TeleportValidationResult
            {
                IsValid = false,
                PatternId = id,
                CandidatePosition = pos,
                RejectionReason = reason
            };
        }
    }
}
