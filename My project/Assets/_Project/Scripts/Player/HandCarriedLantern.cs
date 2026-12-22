using UnityEngine;

namespace EndlessHallway.Player
{
    /// <summary>
    /// Carries a lantern in the first-person body's left hand: the left arm is raised with two-bone IK to a
    /// hold point low and to the left of the view, the fingers close round the handle, and the lantern hangs
    /// from the fist upright under gravity with a little lagging swing as the player turns and walks.
    /// Runs after <see cref="FirstPersonBody"/> so it poses on top of the animated and anchored body.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public class HandCarriedLantern : MonoBehaviour
    {
        [SerializeField] private FirstPersonBody body;
        [SerializeField] private FirstPersonController controller;

        [Header("Hold point (camera-pivot space, metres)")]
        [SerializeField] private Vector3 holdOffset = new Vector3(-0.27f, -0.40f, 0.42f);
        [Tooltip("How much of the view pitch the hold point follows, so the lantern stays in view without folding the arm.")]
        [SerializeField, Range(0f, 1f)] private float pitchFollow = 0.45f;
        [SerializeField] private float maxPitchFollowDegrees = 28f;

        [Header("Lantern")]
        [Tooltip("The handle's grip point in the lantern root's local space.")]
        [SerializeField] private Vector3 handleLocal = new Vector3(0f, 0.3f, 0f);
        [SerializeField, Range(1f, 30f)] private float swingLag = 7f;
        [SerializeField, Range(0f, 25f)] private float maxSwingDegrees = 14f;
        [SerializeField, Range(0f, 1f)] private float armBlendSpeed = 0.35f;

        [Header("Grip")]
        [SerializeField] private float fingerCurlDegrees = 80f;
        [SerializeField] private float gripAlongFingers = 0.07f;
        [SerializeField] private float gripIntoPalm = 0.035f;

        private Animator _animator;
        private Transform _upperArm, _foreArm, _hand;
        private Transform[][] _fingers;
        private Vector3 _alongLocal, _palmLocal, _acrossLocal;
        private float _curlSign = 1f;
        private bool _rigReady;
        private float _weight;
        private Quaternion _swing = Quaternion.identity;
        private Vector3 _lastGrip;
        private Vector3 _gripVelocity;
        private bool _hasLast;

        public bool RigReady => _rigReady;
        public float Weight => _weight;
        public Transform LeftHand => _hand;
        /// <summary>World position of the fist's grip point (where the handle sits).</summary>
        public Vector3 GripWorld { get; private set; }

        private void OnEnable()
        {
            _weight = 0f;
            _hasLast = false;
            _swing = Quaternion.identity;
        }

        private void OnDisable()
        {
            _weight = 0f;
        }

        public void Configure(FirstPersonBody playerBody, FirstPersonController playerController, Vector3 handleLocalPoint)
        {
            body = playerBody;
            controller = playerController;
            handleLocal = handleLocalPoint;
            _rigReady = false;
        }

        private bool EnsureRig()
        {
            if (_rigReady) return true;
            if (controller == null) controller = GetComponentInParent<FirstPersonController>();
            if (body == null && controller != null) body = controller.GetComponentInChildren<FirstPersonBody>(true);
            if (body == null) return false;
            _animator = body.GetComponent<Animator>();
            if (_animator == null || _animator.avatar == null || !_animator.avatar.isHuman) return false;

            _upperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _foreArm = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _hand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _fingers = new[]
            {
                Chain(HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal),
                Chain(HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal),
                Chain(HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal),
                Chain(HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal),
            };
            if (_upperArm == null || _foreArm == null || _hand == null || _fingers[0][0] == null || _fingers[1][0] == null || _fingers[3][0] == null) return false;

            // Hand frame from its own bones, as FirstPersonBody does for the right hand.
            _alongLocal = _fingers[1][0].localPosition.normalized;
            Vector3 across = _fingers[0][0].localPosition - _fingers[3][0].localPosition;
            _acrossLocal = (across - _alongLocal * Vector3.Dot(across, _alongLocal)).normalized;
            _palmLocal = Vector3.Cross(_alongLocal, _acrossLocal).normalized;
            Transform thumb = _animator.GetBoneTransform(HumanBodyBones.LeftThumbProximal);
            if (thumb != null)
            {
                Vector3 t = thumb.localPosition;
                if (Vector3.Dot(t - _alongLocal * Vector3.Dot(t, _alongLocal), _palmLocal) < 0f) _palmLocal = -_palmLocal;
            }
            _curlSign = Vector3.Dot(Quaternion.AngleAxis(90f, _acrossLocal) * _alongLocal, _palmLocal) > 0f ? 1f : -1f;
            _rigReady = true;
            return true;
        }

        private Transform[] Chain(params HumanBodyBones[] bones)
        {
            Transform[] chain = new Transform[bones.Length];
            for (int i = 0; i < bones.Length; i++) chain[i] = _animator.GetBoneTransform(bones[i]);
            return chain;
        }

        private void LateUpdate()
        {
            if (!EnsureRig() || controller == null || controller.CameraPivot == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            _weight = Mathf.MoveTowards(_weight, 1f, dt / Mathf.Max(0.01f, armBlendSpeed));
            float w = Mathf.SmoothStep(0f, 1f, _weight);

            Transform pivot = controller.CameraPivot;
            Vector3 up = Vector3.up;
            Vector3 flatForward = Vector3.ProjectOnPlane(controller.transform.forward, up).normalized;
            if (flatForward.sqrMagnitude < 1e-6f) flatForward = Vector3.forward;
            Vector3 right = Vector3.Cross(up, flatForward);
            float pitch = Mathf.Clamp(controller.Pitch * pitchFollow, -maxPitchFollowDegrees, maxPitchFollowDegrees);
            Quaternion holdFrame = Quaternion.AngleAxis(pitch, right) * Quaternion.LookRotation(flatForward, up);

            // Fist pose: fingers pointing forward and a little down, palm facing in toward the body's centre line.
            Vector3 fingersDir = Quaternion.AngleAxis(25f, right) * flatForward;
            Quaternion handRot = Quaternion.LookRotation(fingersDir, right) * Quaternion.Inverse(Quaternion.LookRotation(_alongLocal, _palmLocal));
            Vector3 gripFromHand = handRot * (_alongLocal * gripAlongFingers + _palmLocal * gripIntoPalm);
            Vector3 gripTarget = pivot.position + holdFrame * holdOffset;
            Vector3 handTarget = gripTarget - gripFromHand;

            Quaternion upperBefore = _upperArm.rotation, foreBefore = _foreArm.rotation, handBefore = _hand.rotation;
            Vector3 elbowHint = _upperArm.position - right * 0.35f - up * 0.3f - flatForward * 0.05f;
            FirstPersonBody.SolveTwoBone(_upperArm, _foreArm, _hand, handTarget, elbowHint);
            if (w < 0.999f)
            {
                _upperArm.rotation = Quaternion.Slerp(upperBefore, _upperArm.rotation, w);
                _foreArm.rotation = Quaternion.Slerp(foreBefore, _foreArm.rotation, w);
            }
            _hand.rotation = Quaternion.Slerp(handBefore, handRot, w);
            CurlFingers(w);

            GripWorld = _hand.position + _hand.rotation * (_alongLocal * gripAlongFingers + _palmLocal * gripIntoPalm);

            // Hang from the grip: upright, facing the way the player faces, tilted by a lagging swing.
            if (_hasLast)
            {
                Vector3 v = (GripWorld - _lastGrip) / dt;
                _gripVelocity = Vector3.Lerp(_gripVelocity, v, 1f - Mathf.Exp(-10f * dt));
            }
            _lastGrip = GripWorld;
            _hasLast = true;
            Vector3 lateral = Vector3.ProjectOnPlane(_gripVelocity, up);
            Vector3 tiltAxis = Vector3.Cross(up, lateral);
            float tilt = Mathf.Clamp(lateral.magnitude * 9f, 0f, maxSwingDegrees);
            Quaternion swingTarget = tiltAxis.sqrMagnitude > 1e-6f ? Quaternion.AngleAxis(-tilt, tiltAxis.normalized) : Quaternion.identity;
            _swing = Quaternion.Slerp(_swing, swingTarget, 1f - Mathf.Exp(-swingLag * dt));

            Quaternion lanternRot = _swing * Quaternion.LookRotation(flatForward, up);
            transform.rotation = lanternRot;
            transform.position = GripWorld - lanternRot * Vector3.Scale(handleLocal, transform.lossyScale);
        }

        private void CurlFingers(float weight)
        {
            Vector3 axis = _hand.rotation * _acrossLocal;
            float[] perJoint = { 0.95f, 1.1f, 0.85f };
            foreach (Transform[] finger in _fingers)
            {
                for (int j = 0; j < finger.Length; j++)
                {
                    if (finger[j] == null) continue;
                    finger[j].rotation = Quaternion.AngleAxis(_curlSign * fingerCurlDegrees * perJoint[j] * weight, axis) * finger[j].rotation;
                }
            }
        }
    }
}
