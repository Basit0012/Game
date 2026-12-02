using UnityEngine;
using EndlessHallway.Audio;
using EndlessHallway.Interaction;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// ANOM_01: The woman in the corridor painting subtly tracks the player with her eyes.
    /// </summary>
    public sealed class PaintingEyesAnomalyHandler : AnomalyHandlerBase
    {
        private GameObject _eyeRoot;
        private Transform _leftPupil;
        private Transform _rightPupil;
        private Vector3 _leftBaseLocal;
        private Vector3 _rightBaseLocal;

        public override AnomalyId Id => AnomalyId.Anomaly01_PaintingEyes;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            GameObject canvas = FindSceneObject("WomanWithLamp_Canvas");
            if (canvas == null) return false;

            MeshRenderer mr = canvas.GetComponent<MeshRenderer>();
            if (mr == null) return false;
            Bounds b = mr.bounds;

            _eyeRoot = new GameObject("Anomaly_PaintingEyesOverlay");
            _eyeRoot.transform.position = new Vector3(b.max.x + 0.005f, b.center.y + 0.145f, b.center.z);
            _eyeRoot.transform.rotation = Quaternion.identity;
            context.SnapshotRestorer?.RegisterTemporaryObject(_eyeRoot);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Material scleraMat = new Material(lit);
            scleraMat.color = new Color(0.82f, 0.80f, 0.74f, 1f);
            Material pupilMat = new Material(lit);
            pupilMat.color = new Color(0.03f, 0.02f, 0.02f, 1f);

            _leftPupil = BuildEyePair(_eyeRoot.transform, "Left", new Vector3(0f, 0f, -0.042f), scleraMat, pupilMat, out _leftBaseLocal);
            _rightPupil = BuildEyePair(_eyeRoot.transform, "Right", new Vector3(0f, 0f, 0.042f), scleraMat, pupilMat, out _rightBaseLocal);
            return true;
        }

        public override void Tick(AnomalyExecutionContext context, float deltaTime)
        {
            if (_eyeRoot == null || context?.PlayerCamera == null) return;

            Vector3 toCam = (context.PlayerCamera.transform.position - _eyeRoot.transform.position);
            float zDir = Mathf.Clamp(toCam.z * 0.12f, -0.011f, 0.011f);
            float yDir = Mathf.Clamp(toCam.y * 0.08f, -0.006f, 0.006f);
            Vector3 offset = new Vector3(0f, yDir, zDir);

            if (_leftPupil != null) _leftPupil.localPosition = Vector3.Lerp(_leftPupil.localPosition, _leftBaseLocal + offset, deltaTime * 6f);
            if (_rightPupil != null) _rightPupil.localPosition = Vector3.Lerp(_rightPupil.localPosition, _rightBaseLocal + offset, deltaTime * 6f);
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            if (_eyeRoot != null) Object.Destroy(_eyeRoot);
            _eyeRoot = null;
            _leftPupil = null;
            _rightPupil = null;
        }

        private static Transform BuildEyePair(Transform parent, string tag, Vector3 localPos, Material scleraMat, Material pupilMat, out Vector3 pupilBase)
        {
            GameObject sclera = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sclera.name = $"Sclera_{tag}";
            Object.Destroy(sclera.GetComponent<Collider>());
            sclera.transform.SetParent(parent, false);
            sclera.transform.localPosition = localPos;
            sclera.transform.localScale = new Vector3(0.003f, 0.022f, 0.038f);
            sclera.GetComponent<Renderer>().sharedMaterial = scleraMat;

            GameObject pupil = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pupil.name = $"Pupil_{tag}";
            Object.Destroy(pupil.GetComponent<Collider>());
            pupil.transform.SetParent(parent, false);
            pupilBase = localPos + new Vector3(0.003f, 0f, 0f);
            pupil.transform.localPosition = pupilBase;
            pupil.transform.localScale = new Vector3(0.003f, 0.014f, 0.014f);
            pupil.GetComponent<Renderer>().sharedMaterial = pupilMat;
            return pupil.transform;
        }
    }

    /// <summary>
    /// ANOM_02: Woman with the Lamp canvas vanishes from inside its ornate frame.
    /// </summary>
    public sealed class PaintingDisappearanceAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly02_PaintingDisappearance;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            GameObject canvas = FindSceneObject("WomanWithLamp_Canvas");
            if (canvas == null) return false;

            context.SnapshotRestorer?.CaptureTransform(canvas);
            canvas.SetActive(false);
            return true;
        }
    }

    /// <summary>
    /// ANOM_03: Woman with the Lamp painting is replaced with Daniel Reyes' unfamiliar portrait.
    /// </summary>
    public sealed class WrongPaintingAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly03_WrongPainting;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            GameObject canvas = FindSceneObject("WomanWithLamp_Canvas");
            if (canvas == null || context.AlternatePortraitMaterial == null) return false;

            MeshRenderer mr = canvas.GetComponent<MeshRenderer>();
            if (mr == null) return false;

            context.SnapshotRestorer?.CaptureRenderer(mr);
            mr.sharedMaterial = context.AlternatePortraitMaterial;
            return true;
        }
    }

    /// <summary>
    /// ANOM_04: Vintage elevator gates stand unexpectedly open while keeping interaction and collision intact.
    /// </summary>
    public sealed class ElevatorOpenAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly04_ElevatorOpen;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            InteractableElevator elevator = Object.FindFirstObjectByType<InteractableElevator>();
            if (elevator == null) return false;

            context.SnapshotRestorer?.CaptureElevator(elevator);
            elevator.SetOpenState(true, true);
            context.AudioManager?.PlayPsychologicalCue(PsychologicalCueType.EmptyRoomSound, elevator.transform.position);
            return true;
        }
    }

    /// <summary>
    /// ANOM_05: Elevator indicator glow / call indicator pulses with an impossible sickly reading.
    /// </summary>
    public sealed class ElevatorLightAnomalyHandler : AnomalyHandlerBase
    {
        private Renderer _callGlow;
        private Renderer _cabinBtn1;
        private Renderer _cabinBtn2;
        private MaterialPropertyBlock _block;
        private float _pulsePhase;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public override AnomalyId Id => AnomalyId.Anomaly05_ElevatorLight;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            GameObject callGlowGo = FindSceneObject("CallButtonGlow");
            if (callGlowGo == null) return false;

            _callGlow = callGlowGo.GetComponent<Renderer>();
            _cabinBtn1 = FindSceneObject("CabinBtn_1")?.GetComponent<Renderer>();
            _cabinBtn2 = FindSceneObject("CabinBtn_2")?.GetComponent<Renderer>();
            if (_callGlow == null) return false;

            if (_block == null) _block = new MaterialPropertyBlock();
            context.SnapshotRestorer?.CaptureRenderer(_callGlow);
            if (_cabinBtn1 != null) context.SnapshotRestorer?.CaptureRenderer(_cabinBtn1);
            if (_cabinBtn2 != null) context.SnapshotRestorer?.CaptureRenderer(_cabinBtn2);

            ApplyIndicatorEmission(new Color(1.6f, 0.14f, 0.08f, 1f));
            return true;
        }

        public override void Tick(AnomalyExecutionContext context, float deltaTime)
        {
            _pulsePhase += deltaTime * 5.2f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_pulsePhase);
            Color impossibleColor = Color.Lerp(new Color(1.5f, 0.10f, 0.06f, 1f), new Color(0.25f, 1.35f, 0.45f, 1f), pulse);
            ApplyIndicatorEmission(impossibleColor);
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            if (_block != null)
            {
                _block.Clear();
                if (_callGlow != null) _callGlow.SetPropertyBlock(null);
                if (_cabinBtn1 != null) _cabinBtn1.SetPropertyBlock(null);
                if (_cabinBtn2 != null) _cabinBtn2.SetPropertyBlock(null);
            }
            _callGlow = null;
            _cabinBtn1 = null;
            _cabinBtn2 = null;
        }

        private void ApplyIndicatorEmission(Color color)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            _block.SetColor(EmissionColorId, color);
            if (_callGlow != null) _callGlow.SetPropertyBlock(_block);
            if (_cabinBtn1 != null) _cabinBtn1.SetPropertyBlock(_block);
            if (_cabinBtn2 != null) _cabinBtn2.SetPropertyBlock(_block);
        }
    }

    /// <summary>
    /// ANOM_06: Room 212 door stands ominously open down the corridor while retaining door interaction.
    /// </summary>
    public sealed class OpenRoomDoorAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly06_OpenRoomDoor;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            GameObject doorGo = FindSceneObject("Door_212");
            InteractableDoor door = doorGo != null ? doorGo.GetComponent<InteractableDoor>() : Object.FindFirstObjectByType<InteractableDoor>();
            if (door == null) return false;

            context.SnapshotRestorer?.CaptureDoor(door);
            door.SetOpenState(true, true);
            context.AudioManager?.PlayPsychologicalCue(PsychologicalCueType.UnexplainedFootstep, door.transform.position);
            return true;
        }
    }

    /// <summary>
    /// ANOM_07: Room 214 brass plaque reads 241 visually while Room 214 remains untouched internally.
    /// </summary>
    public sealed class WrongRoomNumberAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly07_WrongRoomNumber;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            GameObject plaque = FindSceneObject("Plaque_214");
            if (plaque == null || context.WrongPlaque241Material == null) return false;

            MeshRenderer mr = plaque.GetComponent<MeshRenderer>();
            if (mr == null) return false;

            context.SnapshotRestorer?.CaptureRenderer(mr);
            mr.sharedMaterial = context.WrongPlaque241Material;
            return true;
        }
    }

    /// <summary>
    /// ANOM_09: Lobby lounge chair shifts into the corridor entry facing back toward the player.
    /// </summary>
    public sealed class MovingChairAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly09_MovingChair;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            GameObject chair = FindSceneObject("mid_century_lounge_chair_2k") ?? FindSceneObject("ArmChair_01_2k");
            if (chair == null) return false;

            context.SnapshotRestorer?.CaptureTransform(chair);
            chair.transform.position = new Vector3(-0.95f, 0f, 4.2f);
            chair.transform.rotation = Quaternion.Euler(270f, 180f, 0f);
            return true;
        }
    }

    /// <summary>
    /// ANOM_10: Corridor console table and its items unexpectedly vanish from the East corridor wall.
    /// </summary>
    public sealed class MissingFurnitureAnomalyHandler : AnomalyHandlerBase
    {
        private static readonly string[] Targets =
        {
            "ClassicConsole_01_2k",
            "brass_candleholders_2k",
            "book_encyclopedia_set_01_2k"
        };

        public override AnomalyId Id => AnomalyId.Anomaly10_MissingFurniture;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            bool anyFound = false;
            for (int i = 0; i < Targets.Length; i++)
            {
                GameObject go = FindSceneObject(Targets[i]);
                if (go == null) continue;
                context.SnapshotRestorer?.CaptureTransform(go);
                go.SetActive(false);
                anyFound = true;
            }
            return anyFound;
        }
    }

    /// <summary>
    /// ANOM_11: One specific corridor segment exhibits damp, mold-stained wallpaper.
    /// </summary>
    public sealed class WrongWallpaperAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly11_WrongWallpaper;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            GameObject seg = FindSceneObject("CorridorSegment_Door_14");
            if (seg == null || context.WrongWallpaperMaterial == null) return false;

            int swapped = 0;
            MeshRenderer[] renderers = seg.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr != null && mr.name.StartsWith("Wall_"))
                {
                    context.SnapshotRestorer?.CaptureRenderer(mr);
                    mr.sharedMaterial = context.WrongWallpaperMaterial;
                    swapped++;
                }
            }
            return swapped > 0;
        }
    }

    /// <summary>
    /// ANOM_12: An unexplained dried dark mark appears subtly along the corridor wall.
    /// </summary>
    public sealed class BloodMarkAnomalyHandler : AnomalyHandlerBase
    {
        private GameObject _decalGo;

        public override AnomalyId Id => AnomalyId.Anomaly12_BloodMark;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            _decalGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _decalGo.name = "Anomaly_BloodMarkDecal";
            Object.Destroy(_decalGo.GetComponent<Collider>());
            _decalGo.transform.position = new Vector3(2.238f, 1.48f, 33.5f);
            _decalGo.transform.rotation = Quaternion.Euler(0f, 90f, 14f);
            _decalGo.transform.localScale = new Vector3(0.72f, 0.92f, 1f);

            MeshRenderer mr = _decalGo.GetComponent<MeshRenderer>();
            if (context.BloodMarkMaterial != null)
            {
                mr.sharedMaterial = context.BloodMarkMaterial;
            }
            else
            {
                Material fallback = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                fallback.color = new Color(0.24f, 0.03f, 0.025f, 1f);
                mr.sharedMaterial = fallback;
            }

            context.SnapshotRestorer?.RegisterTemporaryObject(_decalGo);
            return true;
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            if (_decalGo != null) Object.Destroy(_decalGo);
            _decalGo = null;
        }
    }

    /// <summary>
    /// ANOM_16: Wheelchair appears in a new corridor spot facing South down the hallway.
    /// </summary>
    public sealed class WheelchairAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly16_Wheelchair;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            GameObject wc = FindSceneObject("wheelchair_01_2k");
            if (wc == null) return false;

            context.SnapshotRestorer?.CaptureTransform(wc);
            wc.transform.position = new Vector3(0.95f, 0f, 19.5f);
            wc.transform.rotation = Quaternion.Euler(270f, 180f, 0f);
            context.AudioManager?.PlayPsychologicalCue(PsychologicalCueType.EmptyRoomSound, wc.transform.position);
            return true;
        }
    }

    /// <summary>
    /// ANOM_17: Rusted can rolls unnaturally across the corridor floor with controlled motion and audio.
    /// </summary>
    public sealed class RollingCanAnomalyHandler : AnomalyHandlerBase
    {
        private GameObject _can;
        private bool _rollStarted;
        private float _rollDistanceRemaining;

        public override AnomalyId Id => AnomalyId.Anomaly17_RollingCan;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            _can = FindSceneObject("can_rusted_2k");
            if (_can == null) return false;

            context.SnapshotRestorer?.CaptureTransform(_can);
            _can.transform.position = new Vector3(0.55f, 0.07f, 34.0f);
            _can.transform.rotation = Quaternion.Euler(90f, 12f, 0f);
            _rollStarted = false;
            _rollDistanceRemaining = 7.5f;
            return true;
        }

        public override void Tick(AnomalyExecutionContext context, float deltaTime)
        {
            if (_can == null) return;

            bool shouldRoll = context?.PlayerTransform == null || context.PlayerTransform.position.z >= 14f;
            if (!shouldRoll) return;

            if (!_rollStarted)
            {
                _rollStarted = true;
                if (context?.AudioManager != null && context.CanRollClip != null)
                {
                    context.AudioManager.PlayPositionalClip(context.CanRollClip, _can.transform.position, 0.55f, 0.92f);
                }
            }

            if (_rollDistanceRemaining > 0f)
            {
                float step = Mathf.Min(_rollDistanceRemaining, deltaTime * 2.15f);
                _rollDistanceRemaining -= step;
                Vector3 pos = _can.transform.position;
                pos.z -= step;
                pos.y = 0.07f;
                pos.x = Mathf.Clamp(pos.x, -1.6f, 1.6f);
                _can.transform.position = pos;
                _can.transform.Rotate(Vector3.forward, -step * 340f, Space.World);
            }
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            _can = null;
            _rollStarted = false;
            _rollDistanceRemaining = 0f;
        }
    }

    /// <summary>
    /// ANOM_19: Subtle dark chitin arachnid silhouette scurries across the corridor wall/ceiling without gore.
    /// </summary>
    public sealed class ArachnidAnomalyHandler : AnomalyHandlerBase
    {
        private GameObject _arachnidRoot;
        private Transform[] _legs = new Transform[8];
        private bool _scurryStarted;
        private float _scurryProgress;
        private Vector3 _startPos = new Vector3(-2.16f, 2.30f, 26.5f);
        private Vector3 _endPos = new Vector3(-2.16f, 3.28f, 21.8f);

        public override AnomalyId Id => AnomalyId.Anomaly19_Arachnid;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            _arachnidRoot = new GameObject("Anomaly_Arachnid");
            _arachnidRoot.transform.position = _startPos;
            _arachnidRoot.transform.rotation = Quaternion.Euler(0f, 180f, -90f);

            Material mat = context.ArachnidMaterial;
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.03f, 0.025f, 0.025f, 1f);
                mat.SetFloat("_Smoothness", 0.58f);
            }

            GameObject abdomen = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            abdomen.name = "Abdomen";
            Object.Destroy(abdomen.GetComponent<Collider>());
            abdomen.transform.SetParent(_arachnidRoot.transform, false);
            abdomen.transform.localPosition = new Vector3(0f, 0f, -0.055f);
            abdomen.transform.localScale = new Vector3(0.085f, 0.065f, 0.11f);
            abdomen.GetComponent<Renderer>().sharedMaterial = mat;

            GameObject thorax = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            thorax.name = "Thorax";
            Object.Destroy(thorax.GetComponent<Collider>());
            thorax.transform.SetParent(_arachnidRoot.transform, false);
            thorax.transform.localPosition = new Vector3(0f, 0f, 0.035f);
            thorax.transform.localScale = new Vector3(0.055f, 0.045f, 0.065f);
            thorax.GetComponent<Renderer>().sharedMaterial = mat;

            for (int i = 0; i < 8; i++)
            {
                bool right = i % 2 == 0;
                int pair = i / 2;
                float side = right ? 1f : -1f;
                float zOff = 0.05f - pair * 0.035f;

                GameObject legPivot = new GameObject($"Leg_{i}");
                legPivot.transform.SetParent(_arachnidRoot.transform, false);
                legPivot.transform.localPosition = new Vector3(side * 0.025f, 0.01f, zOff);

                GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(seg.GetComponent<Collider>());
                seg.transform.SetParent(legPivot.transform, false);
                seg.transform.localPosition = new Vector3(side * 0.085f, -0.015f, (pair - 1.5f) * -0.025f);
                seg.transform.localRotation = Quaternion.Euler(0f, side * (pair - 1.5f) * 14f, side * -18f);
                seg.transform.localScale = new Vector3(0.17f, 0.012f, 0.012f);
                seg.GetComponent<Renderer>().sharedMaterial = mat;

                _legs[i] = legPivot.transform;
            }

            _scurryStarted = false;
            _scurryProgress = 0f;
            context.SnapshotRestorer?.RegisterTemporaryObject(_arachnidRoot);
            return true;
        }

        public override void Tick(AnomalyExecutionContext context, float deltaTime)
        {
            if (_arachnidRoot == null) return;

            bool shouldScurry = context?.PlayerTransform == null || context.PlayerTransform.position.z >= 14f;
            if (!shouldScurry) return;

            if (!_scurryStarted)
            {
                _scurryStarted = true;
                if (context?.AudioManager != null && context.ArachnidRustleClip != null)
                {
                    context.AudioManager.PlayPositionalClip(context.ArachnidRustleClip, _arachnidRoot.transform.position, 0.45f, 1.15f);
                }
            }

            if (_scurryProgress < 1f)
            {
                _scurryProgress = Mathf.Min(1f, _scurryProgress + deltaTime * 0.45f);
                _arachnidRoot.transform.position = Vector3.Lerp(_startPos, _endPos, _scurryProgress);

                float phase = Time.time * 28f;
                for (int i = 0; i < _legs.Length; i++)
                {
                    if (_legs[i] == null) continue;
                    float swing = Mathf.Sin(phase + i * 1.1f) * 14f;
                    _legs[i].localRotation = Quaternion.Euler(0f, swing, 0f);
                }
            }
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            if (_arachnidRoot != null) Object.Destroy(_arachnidRoot);
            _arachnidRoot = null;
        }
    }
}
