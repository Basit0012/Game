using System;
using System.Collections.Generic;
using UnityEngine;
using EndlessHallway.Interaction;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// Tracks and manages the repaired Lobby Cork Noticeboard (4 notes, 11 original pins, optional 12th narrative pin),
    /// the Reception Incident Report (Claim 4471-M / Second subject: I. Hale), and the Brass Counter Plate (Loops 1 to 8).
    /// Keeps OriginalPinCount distinct from dynamic hierarchy pin count and prevents duplicate pin creation.
    /// </summary>
    [DisallowMultipleComponent]
    public class NoticeboardPinSystem : MonoBehaviour
    {
        public const int BaselinePinCount = 11;

        [Serializable]
        private struct PinBaseline
        {
            public GameObject PinObject;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public Vector3 LocalScale;
            public bool ActiveSelf;
        }

        [Header("Noticeboard & Pins")]
        [SerializeField] private List<GameObject> originalPins = new List<GameObject>();
        [SerializeField] private GameObject extraNarrativePin;
        [SerializeField] private MeshRenderer[] noteRenderers = new MeshRenderer[4];
        [SerializeField] private Material[] originalNoteMaterials = new Material[4];
        [SerializeField] private Material alteredCorridorNoteMaterial;

        [Header("Extra Pin Prefab Fallback (if no pre-wired disabled ExtraPin exists)")]
        [SerializeField] private GameObject pushPinPrefab;
        [SerializeField] private Material redPinHeadMaterial;
        [SerializeField] private Material steelPinShaftMaterial;

        [Header("Incident Report (Claim 4471-M)")]
        [SerializeField] private InspectableProp incidentReportProp;
        [SerializeField] private MeshRenderer incidentReportRenderer;
        [SerializeField] private Material originalIncidentReportMaterial;
        [SerializeField] private Material rewrittenIncidentReportMaterial;

        [Header("Brass Counter Plate (Loops 1 to 8)")]
        [SerializeField] private MeshRenderer brassCounterPlateRenderer;
        [SerializeField] private Material[] brassLoopMaterials = new Material[8];

        private readonly List<PinBaseline> _pinBaselines = new List<PinBaseline>();
        private string _originalReportName = "Incident Report (Claim 4471-M)";
        private string _originalReportMessage = "Claim 4471-M: Marrow Point Residences (1974). Investigator: I. Hale. Rule: If something is different, go back.";
        private bool _initialized;

        private bool _isMissingPinAnomaly;
        private int _missingPinIndex = -1;
        private bool _isExtraPinAnomaly;
        private bool _isNoticeAltered;
        private bool _isReportRewrittenAnomaly;

        private bool _narrativeExtraPinLocked;
        private bool _narrativeSecondSubjectLocked;
        private int _currentBrassLoop = 1;

        public int OriginalPinCount => _pinBaselines.Count > 0 ? _pinBaselines.Count : originalPins.Count;
        public int ActivePinCount => CountVisiblePins();
        public bool IsPinMissing => _isMissingPinAnomaly;
        public bool IsExtraPinActive => _isExtraPinAnomaly || _narrativeExtraPinLocked;
        public bool IsNoticeAltered => _isNoticeAltered;
        public bool IsIncidentReportRewritten => _isReportRewrittenAnomaly || _narrativeSecondSubjectLocked;
        public bool HasNarrativeFailureMarks => _narrativeExtraPinLocked || _narrativeSecondSubjectLocked;
        public bool NarrativeExtraPinLocked => _narrativeExtraPinLocked;
        public bool NarrativeSecondSubjectLocked => _narrativeSecondSubjectLocked;
        public int CurrentBrassLoopNumber => _currentBrassLoop;

        public event Action<int> OnPinCountChanged;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;

            DiscoverMissingSceneReferences();
            CapturePinBaselines();
            CaptureNoteAndReportBaselines();

            if (extraNarrativePin != null)
            {
                extraNarrativePin.SetActive(false);
            }

            _initialized = true;
            SetBrassPlateLoop(1);
        }

        public void ConfigureRuntimeAssets(
            Material alteredNoticeMat,
            Material rewrittenReportMat,
            GameObject pinPrefab,
            Material redHeadMat,
            Material steelMat,
            Material[] brassMats = null)
        {
            if (alteredNoticeMat != null) alteredCorridorNoteMaterial = alteredNoticeMat;
            if (rewrittenReportMat != null) rewrittenIncidentReportMaterial = rewrittenReportMat;
            if (pinPrefab != null) pushPinPrefab = pinPrefab;
            if (redHeadMat != null) redPinHeadMaterial = redHeadMat;
            if (steelMat != null) steelPinShaftMaterial = steelMat;
            if (brassMats != null && brassMats.Length > 0) brassLoopMaterials = brassMats;
        }

        public void SetMissingPinState(bool missing, int pinIndex = 10)
        {
            InitializeIfNeeded();
            _isMissingPinAnomaly = missing;
            _missingPinIndex = pinIndex;
            ApplyPinStates();
        }

        public void SetExtraPinAnomalyState(bool active)
        {
            InitializeIfNeeded();
            _isExtraPinAnomaly = active;
            ApplyPinStates();
        }

        public void SetAlteredNoticeState(bool altered)
        {
            InitializeIfNeeded();
            _isNoticeAltered = altered;

            if (noteRenderers != null && noteRenderers.Length >= 4 && noteRenderers[3] != null)
            {
                Material target = altered && alteredCorridorNoteMaterial != null
                    ? alteredCorridorNoteMaterial
                    : (originalNoteMaterials != null && originalNoteMaterials.Length >= 4 ? originalNoteMaterials[3] : noteRenderers[3].sharedMaterial);

                if (target != null)
                {
                    noteRenderers[3].sharedMaterial = target;
                }
            }
        }

        public void SetIncidentReportRewriteState(bool rewritten)
        {
            InitializeIfNeeded();
            _isReportRewrittenAnomaly = rewritten;
            ApplyReportState();
        }

        /// <summary>
        /// Failure escalation hook preserving Section 9 narrative markings across a failed loop reset.
        /// </summary>
        public void SetFailureNarrativeState(bool twelvePinsActive, bool secondSubjectRewritten)
        {
            InitializeIfNeeded();
            _narrativeExtraPinLocked = twelvePinsActive;
            _narrativeSecondSubjectLocked = secondSubjectRewritten;
            ApplyPinStates();
            ApplyReportState();
        }

        public void SetBrassPlateLoop(int loopNumber)
        {
            InitializeIfNeeded();
            _currentBrassLoop = Mathf.Clamp(loopNumber, 1, 8);

            if (brassCounterPlateRenderer != null && brassLoopMaterials != null && brassLoopMaterials.Length >= _currentBrassLoop)
            {
                Material mat = brassLoopMaterials[_currentBrassLoop - 1];
                if (mat != null)
                {
                    brassCounterPlateRenderer.sharedMaterial = mat;
                }
            }
        }

        /// <summary>
        /// Restores loop-transient anomalies cleanly. Optionally clears persistent failure markings as well.
        /// </summary>
        public void RestoreToBaseline(bool clearNarrativeFailureMarks = true)
        {
            InitializeIfNeeded();
            _isMissingPinAnomaly = false;
            _missingPinIndex = -1;
            _isExtraPinAnomaly = false;
            _isNoticeAltered = false;
            _isReportRewrittenAnomaly = false;

            if (clearNarrativeFailureMarks)
            {
                _narrativeExtraPinLocked = false;
                _narrativeSecondSubjectLocked = false;
            }

            // Restore exact original transforms and materials for all 11 tracked pins
            for (int i = 0; i < _pinBaselines.Count; i++)
            {
                PinBaseline b = _pinBaselines[i];
                if (b.PinObject == null) continue;
                b.PinObject.transform.localPosition = b.LocalPosition;
                b.PinObject.transform.localRotation = b.LocalRotation;
                b.PinObject.transform.localScale = b.LocalScale;
                b.PinObject.SetActive(b.ActiveSelf);
            }

            for (int i = 0; i < noteRenderers.Length; i++)
            {
                if (noteRenderers[i] != null && i < originalNoteMaterials.Length && originalNoteMaterials[i] != null)
                {
                    noteRenderers[i].sharedMaterial = originalNoteMaterials[i];
                }
            }

            ApplyPinStates();
            ApplyReportState();
        }

        private void ApplyPinStates()
        {
            for (int i = 0; i < _pinBaselines.Count; i++)
            {
                PinBaseline b = _pinBaselines[i];
                if (b.PinObject == null) continue;

                bool shouldHide = _isMissingPinAnomaly && i == Mathf.Clamp(_missingPinIndex, 0, _pinBaselines.Count - 1);
                b.PinObject.SetActive(b.ActiveSelf && !shouldHide);
            }

            bool showExtra = _isExtraPinAnomaly || _narrativeExtraPinLocked;
            if (showExtra && gameObject.scene.isLoaded)
            {
                EnsureSingleExtraPinObject();
                if (extraNarrativePin != null)
                {
                    extraNarrativePin.SetActive(true);
                }
            }
            else if (extraNarrativePin != null)
            {
                extraNarrativePin.SetActive(false);
            }

            OnPinCountChanged?.Invoke(ActivePinCount);
        }

        private void ApplyReportState()
        {
            bool rewritten = _isReportRewrittenAnomaly || _narrativeSecondSubjectLocked;
            if (incidentReportProp != null)
            {
                if (rewritten)
                {
                    incidentReportProp.SetInspectionContent(
                        _originalReportName,
                        "Claim 4471-M: Marrow Point Residences (1974). First subject: D. Reyes. Second subject: I. Hale. If something is different, go back.");
                }
                else
                {
                    incidentReportProp.SetInspectionContent(_originalReportName, _originalReportMessage);
                }
            }

            if (incidentReportRenderer != null)
            {
                Material mat = rewritten && rewrittenIncidentReportMaterial != null
                    ? rewrittenIncidentReportMaterial
                    : originalIncidentReportMaterial;
                if (mat != null)
                {
                    incidentReportRenderer.sharedMaterial = mat;
                }
            }
        }

        private int CountVisiblePins()
        {
            int count = 0;
            for (int i = 0; i < _pinBaselines.Count; i++)
            {
                if (_pinBaselines[i].PinObject != null && _pinBaselines[i].PinObject.activeSelf)
                {
                    count++;
                }
            }

            if (extraNarrativePin != null && extraNarrativePin.activeSelf)
            {
                count++;
            }

            return count;
        }

        private void EnsureSingleExtraPinObject()
        {
            if (extraNarrativePin != null || !gameObject.scene.isLoaded) return;

            GameObject existingExtra = GameObject.Find("CorkPin_12_Extra");
            if (existingExtra != null)
            {
                extraNarrativePin = existingExtra;
                return;
            }

            Transform parent = _pinBaselines.Count > 0 && _pinBaselines[0].PinObject != null
                ? _pinBaselines[0].PinObject.transform.parent
                : transform;

            if (pushPinPrefab != null)
            {
                extraNarrativePin = Instantiate(pushPinPrefab, parent);
                foreach (Renderer r in extraNarrativePin.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "Sphere" && redPinHeadMaterial != null) r.sharedMaterial = redPinHeadMaterial;
                    else if (steelPinShaftMaterial != null) r.sharedMaterial = steelPinShaftMaterial;
                }
            }
            else if (_pinBaselines.Count > 0 && _pinBaselines[0].PinObject != null)
            {
                extraNarrativePin = Instantiate(_pinBaselines[0].PinObject, parent);
            }
            else
            {
                extraNarrativePin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                extraNarrativePin.transform.SetParent(parent, false);
                extraNarrativePin.transform.localScale = Vector3.one * 0.025f;
            }

            extraNarrativePin.name = "CorkPin_12_Extra";
            // Place cleanly at bottom-right of Note 2 (I. Hale note) with zero overlap with CorkPin_04..06
            extraNarrativePin.transform.position = new Vector3(-3.93f, 1.79f, 1.930f);
            extraNarrativePin.transform.rotation = Quaternion.Euler(-89f, -6f, 0f);
            if (_pinBaselines.Count > 0)
            {
                extraNarrativePin.transform.localScale = _pinBaselines[0].LocalScale;
            }
            extraNarrativePin.SetActive(false);
        }

        private void DiscoverMissingSceneReferences()
        {
            if (originalPins.Count == 0)
            {
                for (int i = 1; i <= BaselinePinCount; i++)
                {
                    GameObject pin = GameObject.Find($"CorkPin_{i:00}");
                    if (pin != null)
                    {
                        originalPins.Add(pin);
                    }
                }
            }

            if (extraNarrativePin == null)
            {
                extraNarrativePin = GameObject.Find("CorkPin_12_Extra");
            }

            for (int i = 0; i < 4; i++)
            {
                if (noteRenderers[i] == null)
                {
                    GameObject note = GameObject.Find($"CorkNote_{i + 1}");
                    if (note != null) noteRenderers[i] = note.GetComponent<MeshRenderer>();
                }
            }

            if (incidentReportProp == null || incidentReportRenderer == null)
            {
                GameObject rep = GameObject.Find("IncidentReport_Claim4471M");
                if (rep != null)
                {
                    if (incidentReportProp == null) incidentReportProp = rep.GetComponent<InspectableProp>();
                    if (incidentReportRenderer == null) incidentReportRenderer = rep.GetComponent<MeshRenderer>();
                }
            }

            if (brassCounterPlateRenderer == null)
            {
                GameObject plate = GameObject.Find("BrassCounterPlate");
                if (plate != null)
                {
                    brassCounterPlateRenderer = plate.GetComponent<MeshRenderer>();
                }
            }
        }

        private void CapturePinBaselines()
        {
            _pinBaselines.Clear();
            for (int i = 0; i < originalPins.Count; i++)
            {
                GameObject pin = originalPins[i];
                if (pin == null) continue;

                _pinBaselines.Add(new PinBaseline
                {
                    PinObject = pin,
                    LocalPosition = pin.transform.localPosition,
                    LocalRotation = pin.transform.localRotation,
                    LocalScale = pin.transform.localScale,
                    ActiveSelf = pin.activeSelf
                });
            }
        }

        private void CaptureNoteAndReportBaselines()
        {
            for (int i = 0; i < noteRenderers.Length; i++)
            {
                if (noteRenderers[i] != null && originalNoteMaterials[i] == null)
                {
                    originalNoteMaterials[i] = noteRenderers[i].sharedMaterial;
                }
            }

            if (incidentReportProp != null)
            {
                _originalReportName = incidentReportProp.PropName;
                _originalReportMessage = incidentReportProp.InspectionMessage;
            }

            if (incidentReportRenderer != null && originalIncidentReportMaterial == null)
            {
                originalIncidentReportMaterial = incidentReportRenderer.sharedMaterial;
            }
        }
    }
}
