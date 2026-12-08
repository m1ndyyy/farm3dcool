using UnityEngine;

namespace Farm3D.Player
{
    /// <summary>
    /// Drives the farmer Animator from the CharacterController speed. The FBX
    /// only ships Idle/Walk/Run clips, so riding a machine uses a procedural
    /// seated pose: limb bones are aimed by direction instead of guessed
    /// Euler angles, which keeps the pose correct on any rig orientation.
    /// </summary>
    public sealed class PlayerVisual : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");

        // A seated pelvis rests a little above the cushion, not exactly on it.
        private const float HipsAboveSeat = 0.1f;

        private Animator _animator;
        private PlayerController _player;

        private Transform[] _bones;
        private Vector3[] _bindPositions;
        private Quaternion[] _bindRotations;

        private Transform _hips;
        private Transform _chest;
        private Transform _upperLegL;
        private Transform _lowerLegL;
        private Transform _footL;
        private Transform _upperLegR;
        private Transform _lowerLegR;
        private Transform _footR;
        private Transform _upperArmL;
        private Transform _lowerArmL;
        private Transform _wristL;
        private Transform _upperArmR;
        private Transform _lowerArmR;
        private Transform _wristR;

        private float _shinLengthL;
        private float _shinLengthR;
        private Quaternion _footBindRotationL;
        private Quaternion _footBindRotationR;

        private bool _seated;

        public bool IsSeated => _seated;

        public float HipsAboveSeatMeters => HipsAboveSeat;

        /// <summary>Current world position of the pelvis, used to align the seat.</summary>
        public Vector3 HipsPosition =>
            _hips != null ? _hips.position : transform.position + Vector3.up * 0.9f;

        public void Initialize(PlayerController player, RuntimeAnimatorController controller)
        {
            _player = player;
            _animator = GetComponentInChildren<Animator>();
            if (_animator == null)
            {
                _animator = gameObject.AddComponent<Animator>();
            }

            if (_animator.avatar == null)
            {
                Avatar[] avatars = Resources.LoadAll<Avatar>("Models/Farmer");
                if (avatars.Length > 0)
                {
                    _animator.avatar = avatars[0];
                }
            }

            // Generic FBX rigs do not expose a loadable Avatar sub-asset, so build
            // one from the instantiated hierarchy to bind the clips at runtime.
            if (_animator.avatar == null)
            {
                _animator.avatar = AvatarBuilder.BuildGenericAvatar(gameObject, string.Empty);
            }

            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _animator.runtimeAnimatorController = controller;

            if (controller == null)
            {
                Debug.LogWarning("Farm3D: FarmerController is missing; the farmer will stand still.");
            }

            CacheRig();
        }

        /// <summary>
        /// Switches between the animated locomotion rig and the static seat
        /// pose. Restoring the bind rotations first keeps the transition free
        /// of whatever frame the walk cycle stopped on.
        /// </summary>
        public void SetSeated(bool seated)
        {
            if (_seated == seated)
            {
                return;
            }

            _seated = seated;
            if (seated)
            {
                if (_animator != null)
                {
                    _animator.enabled = false;
                }

                ApplySeatedPose();
                return;
            }

            RestoreBindPose();
            if (_animator != null)
            {
                _animator.enabled = true;
                _animator.Rebind();
                _animator.SetFloat(SpeedId, 0f);
                // Evaluate the default Idle pose immediately so exiting the
                // machine does not flash the bind pose for one frame.
                _animator.Update(0f);
            }
        }

        private void Update()
        {
            if (!_seated && _animator != null && _animator.enabled && _player != null)
            {
                _animator.SetFloat(SpeedId, _player.PlanarSpeed);
            }
        }

        private void CacheRig()
        {
            _bones = GetComponentsInChildren<Transform>(true);
            _bindPositions = new Vector3[_bones.Length];
            _bindRotations = new Quaternion[_bones.Length];

            for (int i = 0; i < _bones.Length; i++)
            {
                _bindPositions[i] = _bones[i].localPosition;
                _bindRotations[i] = _bones[i].localRotation;
            }

            _hips = FindBone("Hips");
            _chest = FindBone("Chest");
            _upperLegL = FindBone("UpperLeg.L");
            _lowerLegL = FindBone("LowerLeg.L");
            _footL = FindBone("Foot.L");
            _upperLegR = FindBone("UpperLeg.R");
            _lowerLegR = FindBone("LowerLeg.R");
            _footR = FindBone("Foot.R");
            _upperArmL = FindBone("UpperArm.L");
            _lowerArmL = FindBone("LowerArm.L");
            _wristL = FindBone("Wrist.L");
            _upperArmR = FindBone("UpperArm.R");
            _lowerArmR = FindBone("LowerArm.R");
            _wristR = FindBone("Wrist.R");

            // The feet are not children of the shins in this rig: they hang
            // off Root so the walk clips can animate them separately. Cache
            // the shin length and the boot's model-space orientation so the
            // seated pose can put them back on the end of each leg.
            _shinLengthL = BoneLength(_lowerLegL, _footL);
            _shinLengthR = BoneLength(_lowerLegR, _footR);
            _footBindRotationL = ModelRotation(_footL);
            _footBindRotationR = ModelRotation(_footR);
        }

        private float BoneLength(Transform from, Transform to)
        {
            return from != null && to != null
                ? Vector3.Distance(from.position, to.position)
                : 0.45f;
        }

        private Quaternion ModelRotation(Transform bone)
        {
            return bone != null
                ? Quaternion.Inverse(transform.rotation) * bone.rotation
                : Quaternion.identity;
        }

        private Transform FindBone(string boneName)
        {
            if (_bones == null)
            {
                return null;
            }

            for (int i = 0; i < _bones.Length; i++)
            {
                if (_bones[i] != null
                    && string.Equals(_bones[i].name, boneName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return _bones[i];
                }
            }

            return null;
        }

        private void RestoreBindPose()
        {
            if (_bones == null)
            {
                return;
            }

            for (int i = 0; i < _bones.Length; i++)
            {
                if (_bones[i] == null)
                {
                    continue;
                }

                _bones[i].localPosition = _bindPositions[i];
                _bones[i].localRotation = _bindRotations[i];
            }
        }

        private void ApplySeatedPose()
        {
            RestoreBindPose();

            // A small forward lean over the steering wheel. Legs are aimed
            // afterwards so they do not inherit the torso tilt.
            AimBone(_hips, _chest, new Vector3(0f, 1f, 0.2f));

            // Thighs slope down to the pedals, shins drop below the knees,
            // then the detached boot bones are snapped to the shin ends.
            AimBone(_upperLegL, _lowerLegL, new Vector3(-0.06f, -0.75f, 1f));
            AimTerminal(_lowerLegL, new Vector3(0f, -1f, 0.18f));
            PlaceFoot(_footL, _lowerLegL, _shinLengthL, _footBindRotationL);

            AimBone(_upperLegR, _lowerLegR, new Vector3(0.06f, -0.75f, 1f));
            AimTerminal(_lowerLegR, new Vector3(0f, -1f, 0.18f));
            PlaceFoot(_footR, _lowerLegR, _shinLengthR, _footBindRotationR);

            // Elbows drop to the ribs while the forearms reach forward to the
            // low steering wheel; this lands the hands on the wheel rim.
            AimBone(_upperArmL, _lowerArmL, new Vector3(-0.08f, -1.35f, 1f));
            AimBone(_lowerArmL, _wristL, new Vector3(0.02f, -0.35f, 1f));
            AimBone(_upperArmR, _lowerArmR, new Vector3(0.08f, -1.35f, 1f));
            AimBone(_lowerArmR, _wristR, new Vector3(-0.02f, -0.35f, 1f));
        }

        private void PlaceFoot(
            Transform foot,
            Transform shin,
            float shinLength,
            Quaternion modelRotation)
        {
            if (foot == null || shin == null)
            {
                return;
            }

            Vector3 ankle = shin.position + shin.TransformDirection(Vector3.up) * shinLength;
            foot.position = ankle;
            foot.rotation = transform.rotation * modelRotation;
        }

        /// <summary>
        /// Rotates a bone so the line to its child points along a direction in
        /// the model's local space. Works without knowing the bone roll or
        /// which local axis the importer assigned to the bone.
        /// </summary>
        private void AimBone(Transform bone, Transform child, Vector3 desiredLocalDirection)
        {
            if (bone == null || child == null)
            {
                return;
            }

            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude < 0.000001f)
            {
                return;
            }

            Vector3 desired = transform.TransformDirection(desiredLocalDirection.normalized);
            Quaternion delta = Quaternion.FromToRotation(current, desired);
            bone.rotation = delta * bone.rotation;
        }

        /// <summary>
        /// Terminal bones have no child to aim at; their local +Y axis follows
        /// the bone in this rig, so use it as the direction vector.
        /// </summary>
        private void AimTerminal(Transform bone, Vector3 desiredLocalDirection)
        {
            if (bone == null)
            {
                return;
            }

            Vector3 current = bone.TransformDirection(Vector3.up);
            if (current.sqrMagnitude < 0.000001f)
            {
                return;
            }

            Vector3 desired = transform.TransformDirection(desiredLocalDirection.normalized);
            Quaternion delta = Quaternion.FromToRotation(current, desired);
            bone.rotation = delta * bone.rotation;
        }
    }
}
