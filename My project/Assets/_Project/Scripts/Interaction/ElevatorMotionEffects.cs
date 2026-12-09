using EndlessHallway.Lighting;
using EndlessHallway.Player;
using UnityEngine;

namespace EndlessHallway.Interaction
{
    /// <summary>
    /// Makes the elevator's journeys visible. Owns no elevator state: it reads
    /// <see cref="InteractableElevator.State"/> and <see cref="InteractableElevator.JourneyProgress01"/>
    /// every frame and draws:
    ///  - the empty shaft behind the gate while the cabin is away, and the cabin's floor edge
    ///    sliding down into view as it arrives;
    ///  - shaft walls and beams scrolling past the gate while the player rides, with the landing
    ///    rising into view at the end;
    ///  - a needle on the brass floor dial above the doors;
    ///  - a camera rumble with start/stop jolts while the player is in the moving cabin.
    /// The cosmetic geometry is built at runtime with no colliders, so it can never block
    /// movement or the interaction raycast.
    /// </summary>
    public class ElevatorMotionEffects : MonoBehaviour
    {
        [SerializeField] private InteractableElevator elevator;
        [Tooltip("Elevator root; all geometry below is in its local space.")]
        [SerializeField] private Transform elevatorRoot;
        [SerializeField] private Texture2D shaftTexture;

        [Header("Doorway (elevator-root local space)")]
        [SerializeField] private float gatePlaneX = -0.04f;
        [SerializeField] private float openingCenterZ;
        [SerializeField] private float openingHalfWidth = 0.66f;
        [SerializeField] private float openingHeight = 2.28f;
        [Tooltip("How far behind the gate (into the cabin) the empty-shaft wall sits.")]
        [SerializeField] private float innerOffset = 0.05f;
        [Tooltip("How far in front of the gate (toward the lobby) the passing-shaft wall sits.")]
        [SerializeField] private float outerOffset = 0.085f;

        [Header("Floor Dial")]
        [SerializeField] private Vector3 dialHubLocal = new Vector3(0.098f, 2.60f, 0f);
        [SerializeField] private float needleLength = 0.15f;
        [SerializeField] private float needleSweepDegrees = 65f;

        [Header("Ride")]
        [SerializeField] private float beamSpacing = 1.25f;
        [Tooltip("Metres of shaft that pass the gate during one ride.")]
        [SerializeField] private float rideTravelMeters = 9.6f;
        [SerializeField, Range(0f, 0.015f)] private float rideShakeMeters = 0.0055f;

        private const int BeamCount = 3;

        private Transform _fxRoot;
        private Transform _innerWall;
        private Transform _innerEdge;
        private Renderer _innerEdgeRenderer;
        private Transform _outerWall;
        private Transform _outerSill;
        private readonly Transform[] _beams = new Transform[BeamCount];
        private Transform _needlePivot;
        private Material _edgeMaterial;
        private CameraHorrorController _cameraFx;
        private FirstPersonController _player;
        private ElevatorState _lastState = (ElevatorState)(-1);
        private bool _shaking;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color EdgeGlow = new Color(0.9f, 0.48f, 0.2f);

        public bool IsShaftVisible => _innerWall != null && (_innerWall.gameObject.activeSelf || _outerWall.gameObject.activeSelf);
        public bool IsRideShaftVisible => _outerWall != null && _outerWall.gameObject.activeSelf;
        public bool IsAwayShaftVisible => _innerWall != null && _innerWall.gameObject.activeSelf;
        public float NeedleAngle => _needlePivot != null ? NormalizeAngle(_needlePivot.localEulerAngles.x) : 0f;
        public bool IsShakingCamera => _shaking;
        public bool IsPlayerInCabin => PlayerInCabin();
        public Transform BeamForTesting(int index) => _beams[index];

        private void Awake()
        {
            if (elevator == null) elevator = GetComponentInChildren<InteractableElevator>(true);
            if (elevator == null) elevator = FindFirstObjectByType<InteractableElevator>();
            if (elevatorRoot == null) elevatorRoot = transform;
            Build();
        }

        private void Start()
        {
            _cameraFx = FindFirstObjectByType<CameraHorrorController>();
            _player = FindFirstObjectByType<FirstPersonController>();
            Refresh();
        }

        private void OnDisable()
        {
            StopShake();
        }

        private void LateUpdate()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (elevator == null || _fxRoot == null)
            {
                return;
            }

            ElevatorState state = elevator.State;
            float k = elevator.JourneyProgress01;
            HandleJolts(state);

            float h = openingHeight;
            switch (state)
            {
                case ElevatorState.Away:
                    ShowInner(0f, 0f);
                    HideOuter();
                    SetNeedle(-needleSweepDegrees);
                    StopShake();
                    break;

                case ElevatorState.Arriving:
                {
                    // The cabin comes down the shaft: its lit floor edge drops into the opening and
                    // the shaft wall gives way above it, revealing the real cabin behind.
                    float reveal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, k));
                    ShowInner(reveal, Mathf.Clamp01(k * 1.4f));
                    HideOuter();
                    SetNeedle(Mathf.Lerp(-needleSweepDegrees, 0f, Mathf.SmoothStep(0f, 1f, k)));
                    StopShake();
                    break;
                }

                case ElevatorState.Riding:
                {
                    HideInner();
                    // Ease in and out: the motor takes up slack, runs, then brakes.
                    float travel = rideTravelMeters * Mathf.SmoothStep(0f, 1f, k);
                    // The landing rises into view from the floor up as the cabin levels off.
                    float landing = h * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 1f, k));
                    ShowOuter(travel, landing);
                    SetNeedle(-needleSweepDegrees * Mathf.Sin(Mathf.PI * k));
                    float envelope = Mathf.Clamp01(k / 0.12f) * Mathf.Clamp01((1f - k) / 0.12f);
                    SetShake(PlayerInCabin() ? rideShakeMeters * (0.35f + 0.65f * envelope) : 0f);
                    break;
                }

                default:
                    HideInner();
                    HideOuter();
                    SetNeedle(0f);
                    StopShake();
                    break;
            }
        }

        private void HandleJolts(ElevatorState state)
        {
            if (state == _lastState)
            {
                return;
            }

            bool inCabin = PlayerInCabin();
            if (_cameraFx != null && inCabin)
            {
                if (state == ElevatorState.Riding) _cameraFx.TriggerImpact(0.32f);
                else if (_lastState == ElevatorState.Riding) _cameraFx.TriggerImpact(0.45f);
            }
            _lastState = state;
        }

        private bool PlayerInCabin()
        {
            if (_player == null || elevatorRoot == null)
            {
                return false;
            }
            Vector3 local = elevatorRoot.InverseTransformPoint(_player.transform.position);
            return local.x < gatePlaneX - 0.08f && local.x > gatePlaneX - 2.6f
                && Mathf.Abs(local.z - openingCenterZ) < 1.3f && local.y < 1.5f;
        }

        // ---------------------------------------------------------------- drawing

        private void ShowInner(float reveal, float glow01)
        {
            float h = openingHeight;
            float top = h * (1f - reveal);
            _innerWall.gameObject.SetActive(true);
            Band(_innerWall, 0f, top, 0f, h);

            bool edge = reveal > 0f || glow01 > 0f;
            _innerEdge.gameObject.SetActive(edge);
            if (edge)
            {
                // The cabin's floor plate, lit from above by the cabin.
                Band(_innerEdge, top - 0.01f, top + 0.07f, 0f, h);
                if (_edgeMaterial != null)
                {
                    _edgeMaterial.SetColor(EmissionColorId, EdgeGlow * (0.04f + 0.42f * glow01));
                }
            }
        }

        private void HideInner()
        {
            if (_innerWall.gameObject.activeSelf) _innerWall.gameObject.SetActive(false);
            if (_innerEdge.gameObject.activeSelf) _innerEdge.gameObject.SetActive(false);
        }

        private void ShowOuter(float travel, float landing)
        {
            float h = openingHeight;
            _outerWall.gameObject.SetActive(true);
            Band(_outerWall, landing, h, 0f, h);

            // Beams move up past the gate: the cabin is going down.
            float cycle = beamSpacing * BeamCount;
            for (int i = 0; i < BeamCount; i++)
            {
                float y = Mathf.Repeat(travel + i * beamSpacing, cycle) - 0.5f;
                _beams[i].gameObject.SetActive(true);
                Band(_beams[i], y, y + 0.22f, landing, h);
            }

            bool sill = landing > 0.001f && landing < h;
            _outerSill.gameObject.SetActive(sill);
            if (sill)
            {
                Band(_outerSill, landing, landing + 0.12f, landing, h);
            }
        }

        private void HideOuter()
        {
            if (_outerWall.gameObject.activeSelf) _outerWall.gameObject.SetActive(false);
            if (_outerSill.gameObject.activeSelf) _outerSill.gameObject.SetActive(false);
            for (int i = 0; i < BeamCount; i++)
            {
                if (_beams[i].gameObject.activeSelf) _beams[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Places a horizontal slab spanning the doorway between y0 and y1, clipped to the opening.</summary>
        private static void Band(Transform band, float y0, float y1, float clipMin, float clipMax)
        {
            float lo = Mathf.Max(y0, clipMin);
            float hi = Mathf.Min(y1, clipMax);
            Renderer r = band.GetComponent<Renderer>();
            if (hi - lo < 0.004f)
            {
                if (r != null) r.enabled = false;
                return;
            }
            if (r != null) r.enabled = true;
            Vector3 p = band.localPosition;
            band.localPosition = new Vector3(p.x, (lo + hi) * 0.5f, p.z);
            Vector3 s = band.localScale;
            band.localScale = new Vector3(s.x, hi - lo, s.z);
        }

        private void SetNeedle(float degrees)
        {
            if (_needlePivot != null)
            {
                _needlePivot.localRotation = Quaternion.Euler(degrees, 0f, 0f);
            }
        }

        private void SetShake(float metres)
        {
            _shaking = metres > 0f;
            if (_cameraFx != null) _cameraFx.SetExternalShake(metres);
        }

        private void StopShake()
        {
            if (!_shaking) return;
            _shaking = false;
            if (_cameraFx != null) _cameraFx.SetExternalShake(0f);
        }

        private static float NormalizeAngle(float a)
        {
            a = Mathf.Repeat(a + 180f, 360f) - 180f;
            return a;
        }

        // ---------------------------------------------------------------- construction

        private void Build()
        {
            if (_fxRoot != null || elevatorRoot == null)
            {
                return;
            }

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");

            Material shaft = new Material(lit) { name = "ElevatorShaft_Runtime" };
            shaft.SetColor("_BaseColor", new Color(0.32f, 0.30f, 0.28f));
            if (shaftTexture != null)
            {
                shaft.SetTexture("_BaseMap", shaftTexture);
                shaft.SetTextureScale("_BaseMap", new Vector2(0.7f, 1.2f));
            }
            shaft.SetFloat("_Smoothness", 0.08f);

            Material beam = new Material(lit) { name = "ElevatorShaftBeam_Runtime" };
            beam.SetColor("_BaseColor", new Color(0.09f, 0.085f, 0.08f));
            if (shaftTexture != null) beam.SetTexture("_BaseMap", shaftTexture);
            beam.SetFloat("_Smoothness", 0.15f);

            _edgeMaterial = new Material(lit) { name = "ElevatorCabinEdge_Runtime" };
            _edgeMaterial.SetColor("_BaseColor", new Color(0.18f, 0.12f, 0.06f));
            _edgeMaterial.EnableKeyword("_EMISSION");
            _edgeMaterial.SetColor(EmissionColorId, EdgeGlow * 0.04f);

            Material needle = new Material(lit) { name = "ElevatorDialNeedle_Runtime" };
            needle.SetColor("_BaseColor", new Color(0.04f, 0.035f, 0.03f));
            needle.SetFloat("_Metallic", 0.6f);
            needle.SetFloat("_Smoothness", 0.55f);

            _fxRoot = new GameObject("ElevatorMotionFX (runtime)").transform;
            _fxRoot.SetParent(elevatorRoot, false);

            float width = openingHalfWidth * 2f;
            float innerX = gatePlaneX - innerOffset;
            float outerX = gatePlaneX + outerOffset;

            _innerWall = Slab("EmptyShaftWall", shaft, innerX, width, 0.02f);
            _innerEdge = Slab("ArrivingCabinEdge", _edgeMaterial, innerX + 0.012f, width, 0.03f);

            _outerWall = Slab("PassingShaftWall", shaft, outerX, width, 0.02f);
            for (int i = 0; i < BeamCount; i++)
            {
                _beams[i] = Slab("PassingShaftBeam_" + i, beam, outerX - 0.015f, width, 0.03f);
            }
            _outerSill = Slab("ArrivingLandingSill", beam, outerX - 0.018f, width, 0.035f);

            _needlePivot = new GameObject("FloorDialNeedlePivot").transform;
            _needlePivot.SetParent(_fxRoot, false);
            _needlePivot.localPosition = dialHubLocal;
            Transform stick = Slab("FloorDialNeedle", needle, 0f, 0.012f, 0.008f, _needlePivot);
            stick.localPosition = new Vector3(0f, needleLength * 0.5f, 0f);
            stick.localScale = new Vector3(0.008f, needleLength, 0.012f);
            Transform hub = Slab("FloorDialHub", needle, 0f, 0.03f, 0.01f, _needlePivot);
            hub.localPosition = Vector3.zero;
            hub.localScale = new Vector3(0.012f, 0.03f, 0.03f);

            HideInner();
            HideOuter();
        }

        private Transform Slab(string objectName, Material material, float x, float widthZ, float thicknessX, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objectName;
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                c.enabled = false;
                Destroy(c);
            }
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Transform t = go.transform;
            t.SetParent(parent != null ? parent : _fxRoot, false);
            t.localPosition = new Vector3(x, openingHeight * 0.5f, openingCenterZ);
            t.localScale = new Vector3(thicknessX, openingHeight, widthZ);
            return t;
        }
    }
}
