using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EndlessHallway.Observer
{
    /// <summary>
    /// Development-only HUD overlay displaying live ObserverAI state, visibility detection,
    /// distance, target position, loop teleport tracking, and chase status.
    /// Hidden automatically in non-development release builds.
    /// </summary>
    public class ObserverDebugOverlay : MonoBehaviour
    {
        [SerializeField] private ObserverAI observer;
        [SerializeField] private bool showOverlay = false;
        [SerializeField] private Key toggleKey = Key.F4;

        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _alertStyle;

        public bool IsOverlayVisible => IsDebugOverlayAllowed() && showOverlay;

        private void Awake()
        {
            if (observer == null)
            {
                observer = GetComponent<ObserverAI>();
                if (observer == null)
                {
                    observer = FindAnyObjectByType<ObserverAI>();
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
            if (!IsDebugOverlayAllowed() || !showOverlay || observer == null)
            {
                return;
            }

            EnsureStyles();

            float width = 390f;
            float height = 270f;
            Rect panelRect = new Rect(Screen.width - width - 16f, 16f, width, height);

            GUI.Box(panelRect, GUIContent.none, _boxStyle);
            GUILayout.BeginArea(new Rect(panelRect.x + 12f, panelRect.y + 10f, width - 24f, height - 20f));

            GUILayout.Label("OBSERVER AI DEBUG [F4]", _headerStyle);
            GUILayout.Label($"State: {observer.CurrentState}", observer.IsChaseActive ? _alertStyle : _labelStyle);
            GUILayout.Label($"Player Visibility: Visible={observer.IsVisibleToPlayer}  |  Looking={observer.IsPlayerLookingAtObserver}", _labelStyle);
            GUILayout.Label($"Distance From Player: {observer.DistanceFromPlayer:F2}m", _labelStyle);
            GUILayout.Label($"Target Position: {observer.CurrentTargetPosition:F2}", _labelStyle);
            GUILayout.Label($"Current Loop: {observer.CurrentLoop}", _labelStyle);
            GUILayout.Label($"Last Teleport Pos: {observer.LastTeleportPosition:F2} ({observer.LastTeleportPatternId})", _labelStyle);
            GUILayout.Label($"Teleports Used This Loop: {observer.TeleportsUsedThisLoop}", _labelStyle);
            GUILayout.Label(FormatUsedPatterns(), _labelStyle);
            GUILayout.Label($"Chase Status: Active={observer.IsChaseActive}  |  CD={observer.ChaseCooldownRemaining:F1}s", _labelStyle);
            GUILayout.Label($"Last Teleport Rejection: {observer.LastRejectedTeleportReason}", _labelStyle);

            GUILayout.EndArea();
        }

        private string FormatUsedPatterns()
        {
            var used = observer.UsedTeleportPatternsThisLoop;
            if (used == null || used.Count == 0)
            {
                return "Used Patterns: None";
            }

            var sb = new StringBuilder("Used Patterns: ");
            int count = 0;
            foreach (string id in used)
            {
                if (count > 0) sb.Append(", ");
                sb.Append(id);
                count++;
                if (count >= 4 && used.Count > 4)
                {
                    sb.Append($" (+{used.Count - 4})");
                    break;
                }
            }
            return sb.ToString();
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
                normal = { textColor = new Color(0.86f, 0.64f, 0.50f) }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true,
                normal = { textColor = new Color(0.88f, 0.87f, 0.82f) }
            };

            _alertStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.35f, 0.30f) }
            };
        }
    }
}
