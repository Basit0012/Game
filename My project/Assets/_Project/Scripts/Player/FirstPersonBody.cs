using UnityEngine;
using UnityEngine.Rendering;

namespace EndlessHallway.Player
{
    /// <summary>
    /// Full-body first-person presentation for the existing <see cref="FirstPersonController"/>.
    /// Sits on the humanoid body model under the player root and:
    ///  - drives the body Animator from the controller's real movement (idle / walk / run / crouch / air),
    ///  - keeps the head out of the camera while it still casts its shadow,
    ///  - bends the spine a little with the view pitch and adds idle breathing,
    ///  - raises the right arm with a two-bone IK so the hand holds the item at the view's hold point,
    ///  - curls the fingers around the held item.
    /// It never moves the CharacterController, the camera or the player's rotation.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(Animator))]
    public class FirstPersonBody : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int MovingId = Animator.StringToHash("Moving");
        private static readonly int SprintId = Animator.StringToHash("Sprint");
        private static readonly int CrouchId = Animator.StringToHash("Crouch");
        private static readonly int AirborneId = Animator.StringToHash("Airborne");
        private static readonly int StrideRateId = Animator.StringToHash("StrideRate");

        [Header("References")]
        [SerializeField] private FirstPersonController controller;
        [Tooltip("Point in front of the view where the held item's grip should sit. Child of the camera pivot.")]
        [SerializeField] private Transform holdTarget;

        [Header("Placement")]
        [Tooltip("Body offset from the player root. A small step back keeps the camera at the eyes instead of inside the face.")]
        [SerializeField] private Vector3 standingOffset = new Vector3(0f, 0f, -0.10f);
        [Tooltip("Extra step back at a full downward look; a real head moves forward over the chest, so the camera must not end up inside the collar.")]
        [SerializeField] private float lookDownPullBack = 0.05f;
        [Tooltip("Extra drop while crouched so the crouch pose's head meets the lowered camera.")]
        [SerializeField] private float crouchDrop = 0.18f;
        [SerializeField] private float crouchBlendSpeed = 8f;
        [Tooltip("Each frame, slide the body so the animated head stays where the standing pose puts it relative to the camera. " +
                 "Clips that lean the torso forward (crouch walk) would otherwise leave the camera inside the shoulders.")]
        [SerializeField] private bool anchorHeadToCamera = true;
        [Tooltip("How quickly the body follows the head anchor (higher = tighter).")]
        [SerializeField] private float headAnchorSharpness = 14f;
        [Tooltip("0 = anchor the head, 1 = anchor the shoulders. Crouch clips crane the head well ahead of the shoulders; " +
                 "anchoring mostly the shoulders keeps the held item within arm's reach (the head is never rendered anyway).")]
        [SerializeField, Range(0f, 1f)] private float anchorShoulderWeight = 0.7f;

        [Header("Locomotion Clips")]
        [Tooltip("Ground speed (m/s) the walk clip was authored at; the cycle rate is scaled to match the real speed to limit foot sliding.")]
        [SerializeField] private float walkClipSpeed = 1.55f;
        [SerializeField] private float runClipSpeed = 3.6f;
        [SerializeField] private float crouchClipSpeed = 0.95f;
        [SerializeField] private float maxStrideRate = 2.2f;

        [Header("Head & Spine")]
        [SerializeField] private bool hideHeadFromCamera = true;
        [Tooltip("Share of an upward look the torso follows.")]
        [SerializeField, Range(0f, 0.6f)] private float spinePitchFollow = 0.22f;
        [Tooltip("Share of a downward look the torso follows (kept small so the chest stays in view).")]
        [SerializeField, Range(0f, 0.6f)] private float spinePitchFollowDown = 0.06f;
        [SerializeField] private float breathingDegrees = 0.9f;
        [SerializeField] private float breathingRate = 0.23f;

        [Header("Right-Hand Hold")]
        [SerializeField] private float holdBlendSpeed = 6f;
        [SerializeField] private float holdRotationLag = 14f;
        [Tooltip("Beyond this downward look (degrees) the hand stops travelling with the view and only the torch tilts, " +
                 "so the arm never folds up against the lens.")]
        [SerializeField, Range(10f, 80f)] private float maxHoldPitchDown = 30f;
        [SerializeField] private float fingerCurlDegrees = 68f;
        [Tooltip("Grip point in the hand, as fractions along the fingers and toward the palm (metres).")]
        [SerializeField] private float gripAlongFingers = 0.075f;
        [SerializeField] private float gripIntoPalm = 0.032f;
        [Tooltip("Walk/run sway of the hold point (metres).")]
        [SerializeField] private float walkSway = 0.012f;
        [SerializeField] private float runSway = 0.03f;

        [System.NonSerialized] private Animator _animator;
        [System.NonSerialized] private Transform _upperArm, _foreArm, _hand;
        [System.NonSerialized] private Transform _spine, _chest, _upperChest;
        [System.NonSerialized] private Transform[][] _fingers;
        [System.NonSerialized] private Transform _thumbIntermediate, _thumbDistal;

        // Grip frame in hand-local space.
        [System.NonSerialized] private Vector3 _gripLocal;
        [System.NonSerialized] private Quaternion _itemLocalRotation = Quaternion.identity;
        [System.NonSerialized] private float _curlSign = 1f;
        [System.NonSerialized] private Vector3 _curlAxisLocal = Vector3.right;
        [System.NonSerialized] private bool _rigReady;

        [System.NonSerialized] private float _holdWeight;
        [System.NonSerialized] private bool _holdRequested = true;
        [System.NonSerialized] private Quaternion _laggedHoldRotation = Quaternion.identity;
        [System.NonSerialized] private bool _hasLaggedRotation;
        [System.NonSerialized] private float _swayPhase;
        [System.NonSerialized] private float _breathPhase;
        [System.NonSerialized] private float _crouchBlend;
        [System.NonSerialized] private float _airTime;
        [System.NonSerialized] private Transform _head, _leftUpperArm;
        [System.NonSerialized] private bool _anchorCalibrated;
        [System.NonSerialized] private Vector3 _headRestFromEye;
        [System.NonSerialized] private Vector3 _anchoredBodyPos;
        [System.NonSerialized] private float _lookDown01;
        [System.NonSerialized] private float _settleTime;

        public Animator Animator => _animator;
        public Transform RightHand => _hand;
        public Transform HoldTarget => holdTarget;
        public float HoldWeight => _holdWeight;
        public bool RigReady => _rigReady;

        /// <summary>Raise (true) or lower (false) the right arm to the hold point.</summary>
        public bool HoldRequested
        {
            get => _holdRequested;
            set => _holdRequested = value;
        }

        /// <summary>Local position and rotation, relative to the right hand, at which a held item sits in the grip.</summary>
        public void GetItemPoseInHand(out Vector3 localPosition, out Quaternion localRotation)
        {
            EnsureRig();
            localPosition = _gripLocal;
            localRotation = _itemLocalRotation;
        }

        private void Awake()
        {
            // Rebuild the bone caches from scratch; never trust state carried over from edit time.
            _rigReady = false;
            EnsureRig();
            if (controller == null) controller = GetComponentInParent<FirstPersonController>();
            if (hideHeadFromCamera) HideHeadFromCamera();
            foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                // The body is always right next to the camera; never let bounds culling drop a limb.
                smr.updateWhenOffscreen = true;
            }
        }

        private void EnsureRig()
        {
            if (_rigReady) return;
            _animator = GetComponent<Animator>();
            if (_animator == null || _animator.avatar == null || !_animator.avatar.isHuman) return;

            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            _upperArm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _foreArm = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _hand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
            _leftUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            _chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
            _upperChest = _animator.GetBoneTransform(HumanBodyBones.UpperChest);
            _thumbIntermediate = _animator.GetBoneTransform(HumanBodyBones.RightThumbIntermediate);
            _thumbDistal = _animator.GetBoneTransform(HumanBodyBones.RightThumbDistal);
            _fingers = new[]
            {
                Chain(HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal),
                Chain(HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal),
                Chain(HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal),
                Chain(HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal),
            };
            if (_upperArm == null || _foreArm == null || _hand == null || _fingers[0][0] == null || _fingers[1][0] == null || _fingers[3][0] == null) return;

            // Grip frame from the hand's own bones, so it holds for any humanoid rig orientation:
            // fingers run wrist -> middle knuckle, the flashlight lies across the knuckles (little -> index),
            // and the palm faces the side the fingers curl toward.
            Vector3 along = _fingers[1][0].localPosition.normalized;
            Vector3 across = _fingers[0][0].localPosition - _fingers[3][0].localPosition;
            across = (across - along * Vector3.Dot(across, along)).normalized;
            Vector3 palm = Vector3.Cross(along, across).normalized;
            Transform thumb = _animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            if (thumb != null)
            {
                // The thumb root sits on the palm side of the hand plane.
                Vector3 t = thumb.localPosition;
                if (Vector3.Dot(t - along * Vector3.Dot(t, along), palm) < 0f) palm = -palm;
            }

            _curlAxisLocal = across;
            _curlSign = Vector3.Dot(Quaternion.AngleAxis(90f, across) * along, palm) > 0f ? 1f : -1f;
            _gripLocal = along * gripAlongFingers + palm * gripIntoPalm;
            _itemLocalRotation = Quaternion.LookRotation(across, palm);
            _rigReady = true;
        }

        private Transform[] Chain(params HumanBodyBones[] bones)
        {
            Transform[] chain = new Transform[bones.Length];
            for (int i = 0; i < bones.Length; i++) chain[i] = _animator.GetBoneTransform(bones[i]);
            return chain;
        }

        private void HideHeadFromCamera()
        {
            foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string n = smr.name.ToLowerInvariant();
                if (n.Contains("head") || n.Contains("eye") || n.Contains("cornea") || n.Contains("teeth") || n.Contains("lash") || n.Contains("glasses") || n.Contains("hair"))
                {
                    // Still in the world: it casts the head's shadow, but the camera never renders it.
                    smr.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                }
            }
        }

        private void Update()
        {
            // Rebuild caches if they were cleared (e.g. a script reload while playing in the editor).
            if (!_rigReady) EnsureRig();
            if (controller == null || _animator == null) return;
            float dt = Time.deltaTime;

            Vector3 v = controller.HorizontalVelocity;
            float speed = new Vector2(v.x, v.z).magnitude;
            bool moving = speed > 0.15f;
            bool crouch = controller.IsCrouching;
            bool sprint = controller.IsSprinting && moving;
            _airTime = controller.IsGrounded ? 0f : _airTime + dt;

            float clipSpeed = crouch ? crouchClipSpeed : (sprint ? runClipSpeed : walkClipSpeed);
            float stride = moving ? Mathf.Clamp(speed / Mathf.Max(0.1f, clipSpeed), 0.6f, maxStrideRate) : 1f;

            _animator.SetFloat(SpeedId, speed, 0.1f, dt);
            _animator.SetBool(MovingId, moving);
            _animator.SetBool(SprintId, sprint);
            _animator.SetBool(CrouchId, crouch);
            _animator.SetBool(AirborneId, _airTime > 0.18f);
            _animator.SetFloat(StrideRateId, stride, 0.15f, dt);

            _crouchBlend = Mathf.MoveTowards(_crouchBlend, crouch ? 1f : 0f, dt * crouchBlendSpeed * 0.5f);
            _lookDown01 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(controller.Pitch / 75f));
            if (!_anchorCalibrated)
            {
                // Fallback until the head anchor has been measured.
                transform.localPosition = standingOffset
                    + Vector3.back * (lookDownPullBack * _lookDown01)
                    + Vector3.down * (crouchDrop * Mathf.SmoothStep(0f, 1f, _crouchBlend));
            }
            transform.localRotation = Quaternion.identity;

            _swayPhase += dt * (moving ? (sprint ? 9.5f : 6.2f) * Mathf.Clamp(stride, 0.6f, 1.4f) : 0f);
            _breathPhase += dt * breathingRate * Mathf.PI * 2f;
            _holdWeight = Mathf.MoveTowards(_holdWeight, _holdRequested && _rigReady ? 1f : 0f, dt * holdBlendSpeed * 0.5f);
        }

        private void LateUpdate()
        {
            if (!_rigReady || controller == null) return;
            AnchorHead();
            ApplySpine();
            if (_holdWeight > 0.001f && holdTarget != null) ApplyHold();
        }

        /// <summary>
        /// Keeps the animated head at the same spot relative to the camera as in the standing idle pose, by sliding
        /// the whole body (never the camera). The rest relation is measured once from the tuned standing placement.
        /// </summary>
        private void AnchorHead()
        {
            Transform parent = transform.parent;
            Transform pivot = controller.CameraPivot;
            if (!anchorHeadToCamera || _head == null || parent == null || pivot == null) return;

            // Head position as produced by the pose alone (independent of where the body is placed).
            Vector3 anchorWorld = _head.position;
            if (_leftUpperArm != null)
            {
                Vector3 shoulders = (_leftUpperArm.position + _upperArm.position) * 0.5f;
                anchorWorld = Vector3.Lerp(_head.position, shoulders, anchorShoulderWeight);
            }
            Vector3 headInBody = parent.InverseTransformPoint(anchorWorld) - transform.localPosition;
            Vector3 eye = parent.InverseTransformPoint(pivot.position);

            if (!_anchorCalibrated)
            {
                // Calibrate only from a settled standing idle pose (not mid-blend from a fall or crouch).
                Vector3 hv = controller.HorizontalVelocity;
                bool settled = !controller.IsCrouching && controller.IsGrounded && _crouchBlend < 0.01f
                    && new Vector2(hv.x, hv.z).sqrMagnitude < 0.0025f
                    && !_animator.IsInTransition(0) && _animator.GetCurrentAnimatorStateInfo(0).IsName("Idle");
                _settleTime = settled ? _settleTime + Time.deltaTime : 0f;
                if (_settleTime < 0.35f) return;
                _headRestFromEye = (headInBody + standingOffset) - eye;
                _anchoredBodyPos = standingOffset;
                _anchorCalibrated = true;
            }

            Vector3 desired = eye + _headRestFromEye - headInBody;
            float k = 1f - Mathf.Exp(-headAnchorSharpness * Time.deltaTime);
            _anchoredBodyPos = Vector3.Lerp(_anchoredBodyPos, desired, k);
            transform.localPosition = _anchoredBodyPos + Vector3.back * (lookDownPullBack * _lookDown01);
        }

        private void ApplySpine()
        {
            // Lean the torso a fraction of the view pitch, spread over the spine, plus a slow breath.
            float rawPitch = Mathf.Clamp(controller.Pitch, -70f, 70f);
            float pitch = rawPitch * (rawPitch > 0f ? spinePitchFollowDown : spinePitchFollow);
            float breath = Mathf.Sin(_breathPhase) * breathingDegrees;
            Vector3 axis = controller.transform.right;
            Transform[] spine = { _spine, _chest, _upperChest };
            int count = 0;
            foreach (Transform t in spine) if (t != null) count++;
            if (count == 0) return;
            foreach (Transform t in spine)
            {
                if (t == null) continue;
                t.rotation = Quaternion.AngleAxis(pitch / count, axis) * t.rotation;
            }
            Transform top = _upperChest != null ? _upperChest : (_chest != null ? _chest : _spine);
            top.rotation = Quaternion.AngleAxis(-breath, axis) * top.rotation;
        }

        private void ApplyHold()
        {
            float dt = Time.deltaTime;
            Quaternion viewRot = holdTarget.rotation;

            // Past maxHoldPitchDown the hold point stops following the view down (the torch still tilts with it),
            // otherwise the target swings under the chin and the forearm folds up into the near plane.
            Vector3 targetPos = holdTarget.position;
            Transform pivot = holdTarget.parent;
            float excess = controller.Pitch - maxHoldPitchDown;
            if (pivot != null && excess > 0f)
            {
                Quaternion undo = Quaternion.AngleAxis(-excess, pivot.right);
                targetPos = pivot.position + undo * (holdTarget.position - pivot.position);
            }
            if (!_hasLaggedRotation) { _laggedHoldRotation = viewRot; _hasLaggedRotation = true; }
            // The arm trails the view very slightly, which reads as weight instead of a glued-on prop.
            _laggedHoldRotation = Quaternion.Slerp(_laggedHoldRotation, viewRot, 1f - Mathf.Exp(-holdRotationLag * dt));

            Vector3 v = controller.HorizontalVelocity;
            float speed01 = Mathf.Clamp01(new Vector2(v.x, v.z).magnitude / Mathf.Max(0.1f, controller.SprintSpeed));
            float sway = Mathf.Lerp(walkSway, runSway, controller.IsSprinting ? 1f : 0f) * Mathf.Clamp01(speed01 * 2.5f);
            Vector3 swayOffset = holdTarget.right * (Mathf.Sin(_swayPhase) * sway) + holdTarget.up * (Mathf.Abs(Mathf.Cos(_swayPhase)) * sway * 0.8f - sway * 0.4f);

            // Hand pose that puts the item's grip on the hold point with the item pointing along the view.
            Quaternion handRot = _laggedHoldRotation * Quaternion.Inverse(_itemLocalRotation);
            Vector3 handPos = targetPos + swayOffset - handRot * Vector3.Scale(_gripLocal, _hand.lossyScale);

            Quaternion animHandRot = _hand.rotation;
            Quaternion upperBefore = _upperArm.rotation;
            Quaternion foreBefore = _foreArm.rotation;

            Vector3 elbowHint = _upperArm.position - controller.transform.forward * 0.1f + controller.transform.right * 0.25f - controller.transform.up * 0.35f;
            SolveTwoBone(_upperArm, _foreArm, _hand, handPos, elbowHint);

            float w = Mathf.SmoothStep(0f, 1f, _holdWeight);
            if (w < 0.999f)
            {
                _upperArm.rotation = Quaternion.Slerp(upperBefore, _upperArm.rotation, w);
                _foreArm.rotation = Quaternion.Slerp(foreBefore, _foreArm.rotation, w);
            }
            _hand.rotation = Quaternion.Slerp(animHandRot, handRot, w);

            CurlFingers(w);
        }

        private void CurlFingers(float weight)
        {
            Vector3 axis = _hand.rotation * _curlAxisLocal;
            float[] perJoint = { 0.85f, 1.1f, 0.8f };
            foreach (Transform[] finger in _fingers)
            {
                for (int j = 0; j < finger.Length; j++)
                {
                    if (finger[j] == null) continue;
                    finger[j].rotation = Quaternion.AngleAxis(_curlSign * fingerCurlDegrees * perJoint[j] * weight, axis) * finger[j].rotation;
                }
            }
            // Thumb wraps over the barrel.
            Vector3 thumbAxis = _hand.rotation * (_fingers[1][0] != null ? _fingers[1][0].localPosition.normalized : Vector3.up);
            if (_thumbIntermediate != null) _thumbIntermediate.rotation = Quaternion.AngleAxis(_curlSign * 25f * weight, thumbAxis) * _thumbIntermediate.rotation;
            if (_thumbDistal != null) _thumbDistal.rotation = Quaternion.AngleAxis(_curlSign * 30f * weight, thumbAxis) * _thumbDistal.rotation;
        }

        /// <summary>Analytic two-bone IK (shoulder-elbow-wrist) in world space with an elbow pole hint.</summary>
        public static void SolveTwoBone(Transform a, Transform b, Transform c, Vector3 target, Vector3 hint)
        {
            Vector3 aPos = a.position, bPos = b.position, cPos = c.position;
            float lab = (bPos - aPos).magnitude;
            float lcb = (cPos - bPos).magnitude;
            float lat = Mathf.Clamp((target - aPos).magnitude, 0.01f, (lab + lcb) * 0.999f);

            float acAb0 = Angle(cPos - aPos, bPos - aPos);
            float baBc0 = Angle(aPos - bPos, cPos - bPos);
            float acAb1 = Mathf.Acos(Mathf.Clamp((lcb * lcb - lab * lab - lat * lat) / (-2f * lab * lat), -1f, 1f));
            float baBc1 = Mathf.Acos(Mathf.Clamp((lat * lat - lab * lab - lcb * lcb) / (-2f * lab * lcb), -1f, 1f));

            Vector3 axis0 = Vector3.Cross(cPos - aPos, bPos - aPos);
            if (axis0.sqrMagnitude < 1e-8f) axis0 = Vector3.Cross(cPos - aPos, hint - aPos);
            if (axis0.sqrMagnitude < 1e-8f) axis0 = Vector3.up;
            axis0.Normalize();

            a.rotation = Quaternion.AngleAxis((acAb1 - acAb0) * Mathf.Rad2Deg, axis0) * a.rotation;
            b.rotation = Quaternion.AngleAxis((baBc1 - baBc0) * Mathf.Rad2Deg, axis0) * b.rotation;

            // Swing the whole chain onto the target.
            cPos = c.position;
            a.rotation = Quaternion.FromToRotation(cPos - aPos, target - aPos) * a.rotation;

            // Twist about the shoulder-target line so the elbow points at the hint.
            Vector3 dir = (target - aPos).normalized;
            Vector3 elbow = Vector3.ProjectOnPlane(b.position - aPos, dir);
            Vector3 pole = Vector3.ProjectOnPlane(hint - aPos, dir);
            if (elbow.sqrMagnitude > 1e-8f && pole.sqrMagnitude > 1e-8f)
            {
                a.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(elbow, pole, dir), dir) * a.rotation;
            }
        }

        private static float Angle(Vector3 x, Vector3 y)
        {
            return Mathf.Acos(Mathf.Clamp(Vector3.Dot(x.normalized, y.normalized), -1f, 1f));
        }
    }
}
