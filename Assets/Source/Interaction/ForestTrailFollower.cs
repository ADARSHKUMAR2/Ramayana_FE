using UnityEngine;
using UnityEngine.Events;

namespace Source.Interaction
{
    public enum TrailTravelMode
    {
        OneShot = 0,
        Loop = 1,
        PingPong = 2
    }

    public class ForestTrailFollower : MonoBehaviour
    {
        public event UnityAction OnTrailDestinationReached;

        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");

        [Header("Path Reference")]
        [SerializeField] private ForestTrailPath _trailPathComponent;

        [Header("Movement Tuning")]
        [SerializeField] private TrailTravelMode _travelMode = TrailTravelMode.OneShot;
        [SerializeField] private float _walkSpeed = 3.2f;
        [SerializeField] private float _turnSpeed = 6.5f;
        [SerializeField] private float _waypointReachRadius = 0.6f;
        [SerializeField] private float _animatorBlendValue = 0.5f;
        [SerializeField] private LayerMask _groundLayers = ~0;
        [SerializeField] private bool _startActive = true;

        [Header("Optional Components")]
        [SerializeField] private Animator _animatorComponent;
        [SerializeField] private CharacterController _characterControllerComponent;

        public bool IsFollowing { get; private set; }
        public int CurrentWaypointIndex { get; private set; }

        private int _direction = 1;
        private bool _hasFinished;

        private void Awake()
        {
            if (_animatorComponent == null)
            {
                _animatorComponent = GetComponent<Animator>();
            }

            if (_characterControllerComponent == null)
            {
                _characterControllerComponent = GetComponent<CharacterController>();
            }

            IsFollowing = _startActive;
        }

        private void Update()
        {
            if (!IsFollowing || _hasFinished || _trailPathComponent == null || _trailPathComponent.WaypointCount == 0)
            {
                UpdateAnimatorSpeed(0f);
                return;
            }

            Vector3 target = _trailPathComponent.GetWorldWaypoint(CurrentWaypointIndex);
            Vector3 toTarget = target - transform.position;
            Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z);

            if (flatDir.magnitude <= _waypointReachRadius)
            {
                AdvanceWaypoint();
                return;
            }

            Vector3 moveDir = flatDir.normalized;
            Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * _turnSpeed);

            Vector3 step = moveDir * (_walkSpeed * Time.deltaTime);
            if (_characterControllerComponent != null && _characterControllerComponent.enabled)
            {
                Vector3 ccMove = step + Physics.gravity * Time.deltaTime;
                _characterControllerComponent.Move(ccMove);
            }
            else
            {
                Vector3 nextPos = transform.position + step;
                if (Physics.Raycast(nextPos + Vector3.up * 3.0f, Vector3.down, out RaycastHit hit, 8.0f, _groundLayers, QueryTriggerInteraction.Ignore))
                {
                    nextPos.y = hit.point.y;
                }
                else
                {
                    nextPos.y = Mathf.Lerp(transform.position.y, target.y, Time.deltaTime * 4.0f);
                }
                transform.position = nextPos;
            }

            UpdateAnimatorSpeed(_animatorBlendValue);
        }

        public void AssignTrail(ForestTrailPath path, bool restart = true)
        {
            _trailPathComponent = path;
            if (restart)
            {
                RestartTrail();
            }
        }

        public void PauseFollowing()
        {
            IsFollowing = false;
            UpdateAnimatorSpeed(0f);
        }

        public void ResumeFollowing()
        {
            if (_hasFinished) return;
            IsFollowing = true;
        }

        public void RestartTrail()
        {
            CurrentWaypointIndex = 0;
            _direction = 1;
            _hasFinished = false;
            IsFollowing = true;
            if (_trailPathComponent != null && _trailPathComponent.WaypointCount > 0)
            {
                transform.position = _trailPathComponent.GetWorldWaypoint(0);
            }
        }

        private void AdvanceWaypoint()
        {
            int count = _trailPathComponent.WaypointCount;
            int nextIndex = CurrentWaypointIndex + _direction;

            if (nextIndex >= count || nextIndex < 0)
            {
                switch (_travelMode)
                {
                    case TrailTravelMode.Loop:
                        CurrentWaypointIndex = 0;
                        break;
                    case TrailTravelMode.PingPong:
                        _direction = -_direction;
                        CurrentWaypointIndex = Mathf.Clamp(CurrentWaypointIndex + _direction, 0, count - 1);
                        break;
                    default:
                        _hasFinished = true;
                        IsFollowing = false;
                        UpdateAnimatorSpeed(0f);
                        OnTrailDestinationReached?.Invoke();
                        break;
                }
                return;
            }

            CurrentWaypointIndex = nextIndex;
        }

        private void UpdateAnimatorSpeed(float value)
        {
            if (_animatorComponent == null) return;
            _animatorComponent.SetFloat(MoveSpeedHash, value, 0.12f, Time.deltaTime);
        }
    }
}
