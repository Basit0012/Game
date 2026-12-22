using UnityEngine;
using UnityEngine.InputSystem;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// Development-only Anomaly and Loop debug panel toggled via F6 (hidden by default).
    /// </summary>
    [DisallowMultipleComponent]
    public class AnomalyDebugOverlay : MonoBehaviour
    {
        [SerializeField] private LoopManager loopManager;
        [SerializeField] private AnomalyManager anomalyManager;
        [SerializeField] private NoticeboardPinSystem noticeboardSystem;
        [SerializeField] private Key toggleKey = Key.F6;
        [SerializeField] private bool showOverlay = false;

        private bool _showAnomalyIds;
        private AnomalyId _selectedForceId = AnomalyId.Anomaly01_PaintingEyes;

        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;

        public bool IsOverlayVisible => showOverlay;

        private void Start()
        {
            if (loopManager == null) loopManager = FindFirstObjectByType<LoopManager>();
            if (anomalyManager == null) anomalyManager = FindFirstObjectByType<AnomalyManager>();
            if (noticeboardSystem == null) noticeboardSystem = FindFirstObjectByType<NoticeboardPinSystem>();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
            {
                ToggleOverlay();
            }
        }

        public void ToggleOverlay()
        {
            SetOverlayVisible(!showOverlay);
        }

        public void SetOverlayVisible(bool visible)
        {
            showOverlay = visible;
        }

        private void OnGUI()
        {
            if (!showOverlay) return;
            EnsureStyles();

            const float width = 360f;
            float height = _showAnomalyIds ? 520f : 390f;
            Rect panelRect = new Rect(16f, Screen.height - height - 16f, width, height);
            GUI.Box(panelRect, GUIContent.none, _boxStyle);

            GUILayout.BeginArea(new Rect(panelRect.x + 12f, panelRect.y + 10f, width - 24f, height - 20f));
            GUILayout.Label($"ANOMALY & LOOP DEBUG [{toggleKey}]", _headerStyle);

            if (loopManager != null && anomalyManager != null)
            {
                string selectedLabel = anomalyManager.CurrentSelectedDefinition != null
                    ? $"{anomalyManager.CurrentSelectedDefinition.UniqueCode} ({anomalyManager.CurrentSelectedDefinition.DevDisplayName})"
                    : "None (Genuine No-Anomaly)";
                float noAnomPct = anomalyManager.GetEffectiveNoAnomalyProbability(loopManager.CurrentLoop) * 100f;
                int pinCount = noticeboardSystem != null ? noticeboardSystem.ActivePinCount : 11;

                GUILayout.Label($"Loop: {loopManager.CurrentLoop}/8 | State: {loopManager.CurrentLoopState}", _labelStyle);
                GUILayout.Label($"Selected Anomaly: {selectedLabel}", _labelStyle);
                GUILayout.Label($"Active: {anomalyManager.HasActiveAnomaly} | No-Anomaly Chance: {noAnomPct:F0}%", _labelStyle);
                GUILayout.Label($"Last Decision: {loopManager.LastDecision} (Correct={loopManager.LastDecisionWasCorrect})", _labelStyle);
                GUILayout.Label($"Noticeboard Pins: {pinCount} (Baseline=11) | Bruise={loopManager.HasFourFingerBruise}", _labelStyle);
                GUILayout.Label($"Last Reset: {anomalyManager.LastResetResult}", _labelStyle);

                GUILayout.Space(6f);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Force Next Anomaly"))
                {
                    int next = ((int)_selectedForceId % 20) + 1;
                    _selectedForceId = (AnomalyId)next;
                    loopManager.BeginLoop(loopManager.CurrentLoop, false, _selectedForceId, false);
                }
                if (GUILayout.Button("Force No-Anomaly"))
                {
                    loopManager.BeginLoop(loopManager.CurrentLoop, true, null, false);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Submit GO BACK"))
                {
                    loopManager.SubmitDecision(LoopDecision.GoBack, false);
                }
                if (GUILayout.Button("Submit GO ON"))
                {
                    loopManager.SubmitDecision(LoopDecision.GoOn, false);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Reset Current Loop"))
                {
                    loopManager.BeginLoop(loopManager.CurrentLoop, null, null, true);
                }
                if (GUILayout.Button("Restore All"))
                {
                    anomalyManager.DeactivateAndRestoreAll(true);
                }
                GUILayout.EndHorizontal();

                _showAnomalyIds = GUILayout.Toggle(_showAnomalyIds, "Show 20 Anomaly IDs");
                if (_showAnomalyIds)
                {
                    for (int i = 0; i < anomalyManager.Definitions.Count; i++)
                    {
                        var d = anomalyManager.Definitions[i];
                        if (d != null)
                        {
                            GUILayout.Label($"  {d.UniqueCode}: {d.DevDisplayName} [L{d.MinLoop}-{d.MaxLoop}]", _labelStyle);
                        }
                    }
                }
            }
            else
            {
                GUILayout.Label("LoopManager or AnomalyManager not found.", _labelStyle);
            }

            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            Texture2D bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.05f, 0.05f, 0.05f, 0.84f));
            bg.Apply();

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = bg;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };
            _headerStyle.normal.textColor = new Color(0.95f, 0.80f, 0.42f);

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11
            };
            _labelStyle.normal.textColor = Color.white;
        }
    }
}
