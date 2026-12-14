using UnityEngine;
using Source.Interaction;

namespace Source.Quests
{
    /// <summary>
    /// Moves companion NPCs (Goddess Sita, Lord Lakshmana) smoothly alongside Lord Rama
    /// once the exile journey beyond Ayodhya begins, keeping formation via CharacterController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ExileCompanionFollower : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");

        [Header("Formation & Activation")]
        [SerializeField] private Transform _leaderTransform;
        [SerializeField] private QuestManager _questManager;
        [SerializeField] private QuestObjectiveId _activateWhenObjectiveUnlocks = QuestObjectiveId.ClearExileForestTrail;
        [SerializeField] private Vector3 _formationOffset = new Vector3(-1.35f, 0f, -1.85f);

        [Header("Locomotion")]
        [SerializeField] private float _walkSpeed = 3.9f;
        [SerializeField] private float _sprintCatchupSpeed = 6.2f;
        [SerializeField] private float _stopDistance = 0.65f;
        [SerializeField] private float _teleportDistance = 24f;
        [SerializeField] private float _turnSpeed = 9f;
        [SerializeField] private float _gravity = -18f;

        public bool IsPaused { get; set; }

        private CharacterController _cc;
        private Animator _animator;
        private bool _hasUnlockedFollow;
        private float _verticalVelocity;
        private float _smoothedBlend;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _animator = GetComponent<Animator>();

            if (_leaderTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) _leaderTransform = player.transform;
            }

            if (_questManager == null)
            {
                _questManager = FindAnyObjectByType<QuestManager>();
            }
        }

        private void Update()
        {
            if (IsPaused)
            {
                return;
            }

            if (_cc == null || !_cc.enabled)
            {
                SetMoveBlend(0f);
                return;
            }

            if (!_hasUnlockedFollow)
            {
                if (_questManager == null) _questManager = FindAnyObjectByType<QuestManager>();
                if (_questManager != null && _questManager.IsObjectiveCurrentlyActive(_activateWhenObjectiveUnlocks))
                {
                    _hasUnlockedFollow = true;
                }
            }

            ApplyGravity();

            if (!_hasUnlockedFollow || _leaderTransform == null)
            {
                _cc.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
                SetMoveBlend(0f);
                return;
            }

            Vector3 desiredWorld = _leaderTransform.position + _leaderTransform.TransformDirection(_formationOffset);
            Vector3 toTarget = desiredWorld - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist > _teleportDistance)
            {
                _cc.enabled = false;
                transform.position = new Vector3(desiredWorld.x, _leaderTransform.position.y + 0.05f, desiredWorld.z);
                transform.rotation = _leaderTransform.rotation;
                _cc.enabled = true;
                SetMoveBlend(0f);
                return;
            }

            Vector3 horizontalMove = Vector3.zero;
            float targetBlend = 0f;

            if (dist > _stopDistance)
            {
                Vector3 dir = toTarget / dist;
                bool sprint = dist > 4.2f;
                float speed = sprint ? _sprintCatchupSpeed : Mathf.Lerp(_walkSpeed * 0.65f, _walkSpeed, Mathf.Clamp01((dist - _stopDistance) / 2.2f));
                horizontalMove = dir * speed;
                targetBlend = sprint ? 1f : 0.5f;

                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, _turnSpeed * Time.deltaTime);
            }
            else
            {
                // Face calmly toward Rama's heading when paused together
                Vector3 fwd = _leaderTransform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.01f)
                {
                    Quaternion idleRot = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, idleRot, _turnSpeed * 0.5f * Time.deltaTime);
                }
            }

            Vector3 move = horizontalMove + new Vector3(0f, _verticalVelocity, 0f);
            _cc.Move(move * Time.deltaTime);
            SetMoveBlend(targetBlend);
        }

        private void ApplyGravity()
        {
            if (_cc.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += _gravity * Time.deltaTime;
            }
        }

        private void SetMoveBlend(float targetBlend)
        {
            if (_animator == null) return;
            _smoothedBlend = Mathf.Lerp(_smoothedBlend, targetBlend, Time.deltaTime * 10f);
            _animator.SetFloat(MoveSpeedHash, _smoothedBlend);
            _animator.SetBool(IsGroundedHash, _cc != null && _cc.isGrounded);
        }
    }
}
