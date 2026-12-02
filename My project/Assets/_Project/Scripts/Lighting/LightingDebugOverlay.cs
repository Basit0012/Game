using UnityEngine;
using UnityEngine.InputSystem;
using EndlessHallway.Director;

namespace EndlessHallway.Lighting
{
    /// <summary>
    /// Runtime debug panel for Phase 4 Lighting and Camera Horror systems.
    /// Hidden by default and toggled with F5.
    /// </summary>
    [DisallowMultipleComponent]
    public class LightingDebugOverlay : MonoBehaviour
    {
        [SerializeField] private LightingController lightingController;
        [SerializeField] private CameraHorrorController cameraHorrorController;
        [SerializeField] private TensionDirector tensionDirector;
        [SerializeField] private Key toggleKey = Key.F5;
        [SerializeField] private bool showOverlay = false;

        private bool _overrideDreadActive;
        private float _simulatedDread = 35f;

        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;

        public bool IsOverlayVisible => showOverlay;

        private void Start()
        {
            if (lightingController == null) lightingController = FindFirstObjectByType<LightingController>();
            if (cameraHorrorController == null) cameraHorrorController = FindFirstObjectByType<CameraHorrorController>();
            if (tensionDirector == null) tensionDirector = FindFirstObjectByType<TensionDirector>();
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

            const float width = 340f;
            const float height = 390f;
            Rect panelRect = new Rect(Screen.width - width - 16f, 16f, width, height);
            GUI.Box(panelRect, GUIContent.none, _boxStyle);

            GUILayout.BeginArea(new Rect(panelRect.x + 12f, panelRect.y + 10f, width - 24f, height - 20f));
            GUILayout.Label($"LIGHTING & CAMERA HORROR [{toggleKey}]", _headerStyle);

            if (lightingController != null)
            {
                GUILayout.Label($"Dread: {lightingController.CurrentEffectiveDread:F1} ({lightingController.CurrentDreadTier})", _labelStyle);
                GUILayout.Label($"Registered Lights: {lightingController.RegisteredLightCount}", _labelStyle);
                GUILayout.Label($"Blackout Active: {lightingController.IsBlackoutActive} (Factor {lightingController.BlackoutFactor:F2})", _labelStyle);
                GUILayout.Label($"Flicker CD: {lightingController.GlobalFlickerCooldownRemaining:F1}s | Blackout CD: {lightingController.BlackoutCooldownRemaining:F1}s", _labelStyle);
                GUILayout.Label($"Observer State: {lightingController.LastKnownObserverState}", _labelStyle);
            }
            else
            {
                GUILayout.Label("LightingController: Not Found", _labelStyle);
            }

            if (cameraHorrorController != null)
            {
                float fov = cameraHorrorController.TargetCamera != null ? cameraHorrorController.TargetCamera.fieldOfView : 0f;
                GUILayout.Label($"Camera FOV: {fov:F1} | Vignette: {cameraHorrorController.CurrentVignetteIntensity:F2} | Grain: {cameraHorrorController.CurrentFilmGrainIntensity:F2}", _labelStyle);
            }

            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Subtle Flicker") && lightingController != null)
            {
                Vector3 anchor = Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 6f : Vector3.zero;
                LightingEvent evt = LightingEvent.CreateFlicker(FlickerProfile.ShortIrregular, HotelLightingZone.Corridor, anchor, 10f, 1.8f, 0.16f);
                lightingController.TriggerFlickerEvent(evt, true);
            }
            if (GUILayout.Button("Local Dim") && lightingController != null)
            {
                Vector3 anchor = Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 5f : Vector3.zero;
                lightingController.TriggerLocalizedDarkness(anchor, 9f, 4.5f, 0.10f);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Trigger Blackout") && lightingController != null)
            {
                lightingController.TriggerBlackout(3.8f, true);
            }
            if (GUILayout.Button("Reset Lighting") && lightingController != null)
            {
                _overrideDreadActive = false;
                lightingController.ResetAllLighting();
                cameraHorrorController?.RestoreBaselineImmediate();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            bool nextOverride = GUILayout.Toggle(_overrideDreadActive, "Simulate Dread Override");
            if (nextOverride != _overrideDreadActive)
            {
                _overrideDreadActive = nextOverride;
                ApplyDreadOverride();
            }

            if (_overrideDreadActive)
            {
                GUILayout.Label($"Simulated Dread: {_simulatedDread:F0}", _labelStyle);
                float nextDread = GUILayout.HorizontalSlider(_simulatedDread, 0f, 100f);
                if (!Mathf.Approximately(nextDread, _simulatedDread))
                {
                    _simulatedDread = nextDread;
                    ApplyDreadOverride();
                }
            }

            if (cameraHorrorController != null)
            {
                bool nextCamEnabled = GUILayout.Toggle(cameraHorrorController.EffectsEnabled, "Camera Horror Effects Enabled");
                if (nextCamEnabled != cameraHorrorController.EffectsEnabled)
                {
                    cameraHorrorController.EffectsEnabled = nextCamEnabled;
                }
            }

            GUILayout.EndArea();
        }

        private void ApplyDreadOverride()
        {
            float? val = _overrideDreadActive ? _simulatedDread : null;
            lightingController?.SetDebugDreadOverride(val);
            cameraHorrorController?.SetDebugDreadOverride(val);
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            Texture2D bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.05f, 0.05f, 0.05f, 0.82f));
            bg.Apply();

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = bg;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };
            _headerStyle.normal.textColor = new Color(0.95f, 0.82f, 0.45f);

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11
            };
            _labelStyle.normal.textColor = Color.white;
        }
    }
}
