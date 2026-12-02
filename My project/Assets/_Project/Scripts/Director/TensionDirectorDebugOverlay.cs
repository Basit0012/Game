using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EndlessHallway.Director
{
    /// <summary>
    /// Development-only HUD overlay displaying live TensionDirector state, dread level,
    /// scheduled events, cooldowns, and per-event eligibility diagnostics.
    /// Compiled out / hidden in non-development release builds.
    /// </summary>
    public class TensionDirectorDebugOverlay : MonoBehaviour
    {
        [SerializeField] private TensionDirector director;
        [SerializeField] private bool showOverlay = false;
        [SerializeField] private Key toggleKey = Key.F3;

        private readonly List<EventEligibilityInfo> _eligibilityCache = new List<EventEligibilityInfo>();
        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _okStyle;
        private GUIStyle _rejectStyle;

        public bool IsOverlayVisible => IsDebugOverlayAllowed() && showOverlay;

        private void Awake()
        {
            if (director == null)
            {
                director = GetComponent<TensionDirector>();
                if (director == null)
                {
                    director = FindAnyObjectByType<TensionDirector>();
                }
            }
        }

        private void Update()
        {
            if (!IsDebugOverlayAllowed()) return;
            if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
            {
                showOverlay = !showOverlay;
            }
        }

        private static bool IsDebugOverlayAllowed()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return true;
#else
            return Debug.isDebugBuild;
#endif
        }

        private void OnGUI()
        {
            if (!IsDebugOverlayAllowed() || !showOverlay || director == null)
            {
                return;
            }

            EnsureStyles();
            director.EvaluateAllEventEligibility(_eligibilityCache);

            float width = 410f;
            float height = 250f + Mathf.Max(1, _eligibilityCache.Count) * 24f;
            Rect panelRect = new Rect(16f, 16f, width, height);

            GUI.Box(panelRect, GUIContent.none, _boxStyle);
            GUILayout.BeginArea(new Rect(panelRect.x + 12f, panelRect.y + 10f, width - 24f, height - 20f));

            GUILayout.Label($"TENSION DIRECTOR DEBUG [F3]", _headerStyle);
            GUILayout.Label($"Dread: {director.CurrentDread:F1} / 100 (Target {director.TargetDread:F1})", _labelStyle);
            DrawDreadBar(director.CurrentDread / 100f);

            GUILayout.Label($"Loop: {director.CurrentLoop}   |   Failures: {director.RecentFailures}", _labelStyle);
            GUILayout.Label($"Player State: {director.PlayerStateLabel}", _labelStyle);
            GUILayout.Label($"Last Scare: {director.LastScareId}", _labelStyle);

            string nextName = director.ScheduledNextEvent != null
                ? $"{director.ScheduledNextEvent.EventId} in {director.RemainingScheduleSeconds:F1}s"
                : (director.IsInSilenceDrop ? "Silence Drop Active" : "Evaluating...");
            GUILayout.Label($"Next Scheduled: {nextName}", _labelStyle);

            string majorCd = director.MajorScareCooldownRemaining > 0f
                ? $"{director.MajorScareCooldownRemaining:F0}s"
                : (director.IsFalseSafetyActive ? "False-Safety Active" : "Ready");
            GUILayout.Label($"Major Scare Cooldown: {majorCd}   |   False-Safety Done: {director.HasFalseSafetyForMajorScare}", _labelStyle);

            GUILayout.Space(6f);
            GUILayout.Label("Event Eligibility:", _headerStyle);
            for (int i = 0; i < _eligibilityCache.Count; i++)
            {
                EventEligibilityInfo info = _eligibilityCache[i];
                if (info.IsEligible)
                {
                    GUILayout.Label($"  [ELIGIBLE] {info.Event.EventId} (w={info.Event.Weight:F1})", _okStyle);
                }
                else
                {
                    string cdNote = info.RemainingCooldown > 0f ? $" {info.RemainingCooldown:F0}s" : string.Empty;
                    GUILayout.Label($"  [REJECTED] {info.Event.EventId}: {info.RejectionReason}{cdNote}", _rejectStyle);
                }
            }

            GUILayout.EndArea();
        }

        private void DrawDreadBar(float ratio)
        {
            Rect r = GUILayoutUtility.GetRect(360f, 12f);
            Color prev = GUI.color;
            GUI.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);

            GUI.color = Color.Lerp(new Color(0.76f, 0.65f, 0.30f), new Color(0.75f, 0.16f, 0.14f), Mathf.Clamp01(ratio));
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(ratio), r.height), Texture2D.whiteTexture);
            GUI.color = prev;
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            Texture2D bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.05f, 0.05f, 0.06f, 0.84f));
            bg.Apply();

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = bg;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.92f, 0.82f, 0.56f) }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = new Color(0.88f, 0.87f, 0.82f) }
            };

            _okStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                normal = { textColor = new Color(0.55f, 0.85f, 0.52f) }
            };

            _rejectStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                normal = { textColor = new Color(0.82f, 0.52f, 0.44f) }
            };
        }
    }
}
