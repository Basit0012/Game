using UnityEngine;

namespace EndlessHallway.Observer
{
    /// <summary>
    /// Handles camera-frustum visibility and multi-height raycast occlusion detection
    /// so the Observer never false-triggers visibility checks through walls or closed doors.
    /// </summary>
    public sealed class ObserverVisionDetector
    {
        private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

        public void EvaluateVisibility(
            Camera playerCamera,
            Transform playerTransform,
            Transform observerTransform,
            ObserverConfig config,
            out bool isVisibleToPlayer,
            out bool isPlayerLookingDirectly)
        {
            isVisibleToPlayer = false;
            isPlayerLookingDirectly = false;

            if (observerTransform == null || config == null)
            {
                return;
            }

            Vector3 eyePos;
            Vector3 lookForward;
            GetPlayerEyeAndForward(playerCamera, playerTransform, config, out eyePos, out lookForward);

            if (playerCamera == null && playerTransform == null)
            {
                return;
            }

            float maxDist = config.MaxDetectionDistanceMeters;
            Vector3 flatDiff = observerTransform.position - eyePos;
            if (flatDiff.sqrMagnitude > maxDist * maxDist)
            {
                return;
            }

            float[] heights = config.LineOfSightSampleHeights;
            if (heights == null || heights.Length == 0)
            {
                heights = new[] { 1.0f, 1.55f };
            }

            bool anySampleVisible = false;
            bool anySampleDirect = false;

            for (int i = 0; i < heights.Length; i++)
            {
                Vector3 samplePoint = observerTransform.position + Vector3.up * heights[i];
                if (!IsPointInView(playerCamera, lookForward, eyePos, samplePoint, config, out float angleDeg))
                {
                    continue;
                }

                if (HasClearLineOfSight(eyePos, samplePoint, playerTransform, observerTransform, config))
                {
                    anySampleVisible = true;
                    if (angleDeg <= config.DirectLookHalfAngleDegrees)
                    {
                        anySampleDirect = true;
                        break;
                    }
                }
            }

            isVisibleToPlayer = anySampleVisible;
            isPlayerLookingDirectly = anySampleDirect;
        }

        /// <summary>
        /// Checks whether any sample point at an arbitrary candidate world position can be seen by the player camera.
        /// Used to reject teleports inside the player's current field of view.
        /// </summary>
        public bool IsCandidatePositionVisibleToPlayer(
            Vector3 candidateFloorPosition,
            Camera playerCamera,
            Transform playerTransform,
            Transform observerTransformToIgnore,
            ObserverConfig config)
        {
            if (config == null || (playerCamera == null && playerTransform == null))
            {
                return false;
            }

            GetPlayerEyeAndForward(playerCamera, playerTransform, config, out Vector3 eyePos, out Vector3 lookForward);
            float maxDist = config.MaxDetectionDistanceMeters;
            if ((candidateFloorPosition - eyePos).sqrMagnitude > maxDist * maxDist)
            {
                return false;
            }

            float[] heights = config.LineOfSightSampleHeights;
            if (heights == null || heights.Length == 0)
            {
                heights = new[] { 0.9f, 1.6f };
            }

            for (int i = 0; i < heights.Length; i++)
            {
                Vector3 samplePoint = candidateFloorPosition + Vector3.up * heights[i];
                if (!IsPointInView(playerCamera, lookForward, eyePos, samplePoint, config, out _))
                {
                    continue;
                }

                if (HasClearLineOfSight(eyePos, samplePoint, playerTransform, observerTransformToIgnore, config))
                {
                    return true;
                }
            }

            return false;
        }

        private static void GetPlayerEyeAndForward(
            Camera playerCamera,
            Transform playerTransform,
            ObserverConfig config,
            out Vector3 eyePos,
            out Vector3 lookForward)
        {
            if (playerCamera != null)
            {
                eyePos = playerCamera.transform.position;
                lookForward = playerCamera.transform.forward;
                return;
            }

            if (playerTransform != null)
            {
                eyePos = playerTransform.position + Vector3.up * config.PlayerEyeHeightFallbackMeters;
                lookForward = playerTransform.forward;
                return;
            }

            eyePos = Vector3.zero;
            lookForward = Vector3.forward;
        }

        private static bool IsPointInView(
            Camera playerCamera,
            Vector3 lookForward,
            Vector3 eyePos,
            Vector3 targetPoint,
            ObserverConfig config,
            out float angleDegrees)
        {
            Vector3 toTarget = targetPoint - eyePos;
            float dist = toTarget.magnitude;
            if (dist <= 0.001f)
            {
                angleDegrees = 0f;
                return true;
            }

            Vector3 dir = toTarget / dist;
            angleDegrees = Vector3.Angle(lookForward, dir);

            if (playerCamera != null)
            {
                Vector3 vp = playerCamera.WorldToViewportPoint(targetPoint);
                if (vp.z <= 0f)
                {
                    return false;
                }

                float marginNorm = Mathf.Clamp(config.FovMarginDegrees / Mathf.Max(20f, playerCamera.fieldOfView), -0.25f, 0.25f);
                return vp.x >= -marginNorm && vp.x <= 1f + marginNorm &&
                       vp.y >= -marginNorm && vp.y <= 1f + marginNorm;
            }

            return angleDegrees <= config.PeripheralHalfAngleDegrees;
        }

        private bool HasClearLineOfSight(
            Vector3 eyePos,
            Vector3 targetPoint,
            Transform playerTransform,
            Transform observerTransform,
            ObserverConfig config)
        {
            Vector3 delta = targetPoint - eyePos;
            float dist = delta.magnitude;
            if (dist <= 0.05f)
            {
                return true;
            }

            Vector3 dir = delta / dist;
            int hitCount = Physics.RaycastNonAlloc(
                eyePos,
                dir,
                _hitBuffer,
                dist,
                config.OcclusionLayerMask,
                QueryTriggerInteraction.Ignore);

            float closestObstruction = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hitBuffer[i];
                if (hit.collider == null)
                {
                    continue;
                }

                Transform hitTr = hit.collider.transform;
                if (playerTransform != null && hitTr.IsChildOf(playerTransform))
                {
                    continue;
                }

                if (observerTransform != null && hitTr.IsChildOf(observerTransform))
                {
                    continue;
                }

                if (hit.distance < closestObstruction)
                {
                    closestObstruction = hit.distance;
                }
            }

            return closestObstruction >= dist - 0.15f;
        }
    }
}
