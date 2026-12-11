using UnityEngine;

namespace Source.Player
{
    /// <summary>
    /// Adds a light, staggered animation cycle to showcase or ambient Sena characters.
    /// Uses the existing Hanuman rig's idle, victory, and attack clips.
    /// </summary>
    public sealed class VanarSenaAnimationDriver : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField, Min(0f)] private float _startDelay;
        [SerializeField, Min(2f)] private float _cycleLength = 9f;

        private float _elapsed;
        private bool _poseActive;

        private void Awake()
        {
            if (_animator == null) _animator = GetComponent<Animator>();
            if (_animator == null) return;
            _animator.SetFloat("MoveSpeed", 0f);
            _animator.SetBool("IsGrounded", true);
            _animator.SetInteger("PoseState", 0);
        }

        private void Update()
        {
            if (_animator == null) return;
            _elapsed += Time.deltaTime;
            if (_elapsed < _startDelay) return;

            float cycleLength = Mathf.Max(2f, _cycleLength);
            float cycleTime = (_elapsed - _startDelay) % cycleLength;
            bool poseShouldBeActive = cycleTime >= cycleLength * 0.32f && cycleTime < cycleLength * 0.62f;
            if (poseShouldBeActive && !_poseActive)
            {
                _animator.SetInteger("PoseState", 2);
                _poseActive = true;
            }
            else if (!poseShouldBeActive && _poseActive)
            {
                _animator.SetInteger("PoseState", 0);
                _animator.SetTrigger("Attack");
                _poseActive = false;
            }
        }
    }
}
