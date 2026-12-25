using UnityEngine;

namespace Source.UI
{
    public enum LankaAnimState { Idle, Run, Windup, Strike, Hit, Stun, Dead }

    /// <summary>
    /// Expressive procedural skeletal animation driver for the 3 Blender-sculpted
    /// Lanka Rakshasa archetypes (LankaSentinel, SagaraMayavi, SamudraAsura) used in
    /// Chapter 9 and Chapter 10.
    ///
    /// Coordinate convention (Blender Z-up exported with model localRot = Euler(-90, 180, 0)):
    ///   - Model local +Z = World +Y (Up)
    ///   - Model local X rotation = Forward/back pitch (raise/lower arms, nod head, lean body)
    ///   - Model local Y rotation = Side-to-side roll (hulk waddle, stagger tilt)
    ///   - Model local Z rotation = Left/right yaw (torso twist, head scan)
    /// </summary>
    public sealed class LankaEnemyAnimator : MonoBehaviour
    {
        private LankaEnemyType _type;
        private Transform _model, _body, _head, _armL, _armR, _orb1, _orb2;
        private Vector3 _modelBasePos, _modelBaseScale, _orb1BasePos, _orb2BasePos;
        private Quaternion _modelBaseRot, _headBaseRot, _armLBaseRot, _armRBaseRot;

        private LankaAnimState _state = LankaAnimState.Idle;
        private float _stateTime;
        private float _phase;
        private float _moveBlend;
        private float _hitFlash;
        private bool _initialized;

        public void Init(LankaEnemyType type)
        {
            _type = type;
            _model = transform.Find("Model") ?? transform;
            _body = FindPart(_model, "_Body");
            _head = FindPart(_model, "_Head");
            _armL = FindPart(_model, "_ArmL");
            _armR = FindPart(_model, "_ArmR");
            _orb1 = FindPart(_model, "_Brazier1");
            _orb2 = FindPart(_model, "_Brazier2");

            _modelBasePos = _model.localPosition;
            _modelBaseRot = _model.localRotation;
            _modelBaseScale = _model.localScale;
            if (_head != null) _headBaseRot = _head.localRotation;
            if (_armL != null) _armLBaseRot = _armL.localRotation;
            if (_armR != null) _armRBaseRot = _armR.localRotation;
            if (_orb1 != null) _orb1BasePos = _orb1.localPosition;
            if (_orb2 != null) _orb2BasePos = _orb2.localPosition;

            _phase = Random.Range(0f, Mathf.PI * 2f);
            _initialized = true;
        }

        public void SetLocomotion(bool isMoving)
        {
            if (_state == LankaAnimState.Dead) return;
            float target = isMoving ? 1f : 0f;
            _moveBlend = Mathf.MoveTowards(_moveBlend, target, Time.deltaTime * 6f);
            if (_state == LankaAnimState.Idle || _state == LankaAnimState.Run)
                _state = isMoving ? LankaAnimState.Run : LankaAnimState.Idle;
        }

        public void TriggerWindup()
        {
            if (_state == LankaAnimState.Dead) return;
            _state = LankaAnimState.Windup;
            _stateTime = 0f;
        }

        public void TriggerStrike()
        {
            if (_state == LankaAnimState.Dead) return;
            _state = LankaAnimState.Strike;
            _stateTime = 0f;
        }

        public void EndAttack()
        {
            if (_state == LankaAnimState.Windup || _state == LankaAnimState.Strike)
            {
                _state = _moveBlend > 0.25f ? LankaAnimState.Run : LankaAnimState.Idle;
                _stateTime = 0f;
            }
        }

        public void TriggerHit()
        {
            if (_state == LankaAnimState.Dead) return;
            _hitFlash = 0.28f;
            if (_state != LankaAnimState.Windup && _state != LankaAnimState.Strike)
            {
                _state = LankaAnimState.Hit;
                _stateTime = 0f;
            }
        }

        public void SetStunned(bool stunned)
        {
            if (_state == LankaAnimState.Dead) return;
            if (stunned && _state != LankaAnimState.Stun)
            {
                _state = LankaAnimState.Stun;
                _stateTime = 0f;
            }
            else if (!stunned && _state == LankaAnimState.Stun)
            {
                _state = LankaAnimState.Idle;
                _stateTime = 0f;
            }
        }

        public void TriggerDeath()
        {
            _state = LankaAnimState.Dead;
            _stateTime = 0f;
        }

        private void LateUpdate()
        {
            if (!_initialized || _model == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _stateTime += dt;
            _phase += dt * (_moveBlend > 0.1f ? (_type == LankaEnemyType.Sentinel ? 9.5f : 5.6f) : 2.6f);
            if (_hitFlash > 0f) _hitFlash = Mathf.Max(0f, _hitFlash - dt);

            // Reset targets (in model-local Euler offsets from rest pose)
            Vector3 mPos = _modelBasePos;
            Vector3 mRot = Vector3.zero;
            Vector3 mScale = _modelBaseScale;
            Vector3 hRot = Vector3.zero;
            Vector3 lRot = Vector3.zero;
            Vector3 rRot = Vector3.zero;

            // Orbiting storm orbs always swirl around Sagara Mayavi
            if (_type == LankaEnemyType.Mayavi)
            {
                float t = Time.time + _phase * 0.15f;
                float bob = Mathf.Sin(t * 2.8f) * 0.16f;
                mPos.y += bob;
                float orbRad = _state == LankaAnimState.Windup ? 1.25f : 0.92f;
                float orbSpd = _state == LankaAnimState.Windup ? 6.5f : 2.4f;
                float zOff = _orb1BasePos.z + Mathf.Sin(t * 3.1f) * 0.14f;
                if (_orb1 != null)
                {
                    _orb1.localPosition = new Vector3(Mathf.Cos(t * orbSpd) * orbRad, Mathf.Sin(t * orbSpd) * orbRad, zOff);
                    _orb1.Rotate(0f, 0f, 180f * dt, Space.Self);
                }
                if (_orb2 != null)
                {
                    _orb2.localPosition = new Vector3(Mathf.Cos(t * orbSpd + Mathf.PI) * orbRad, Mathf.Sin(t * orbSpd + Mathf.PI) * orbRad, zOff);
                    _orb2.Rotate(0f, 0f, -180f * dt, Space.Self);
                }
            }

            if (_state == LankaAnimState.Dead)
            {
                float u = Mathf.Clamp01(_stateTime / 0.55f);
                float ease = u * u;
                mRot = new Vector3(-86f * ease, 14f * ease, 0f);
                mPos.y -= 0.18f * ease;
                lRot = new Vector3(-45f * ease, 0f, -35f * ease);
                rRot = new Vector3(-40f * ease, 0f, 35f * ease);
                hRot = new Vector3(-25f * ease, 0f, 0f);
                mScale = _modelBaseScale * Mathf.Lerp(1f, 0.05f, ease * ease);
                Apply(mPos, mRot, mScale, hRot, lRot, rRot, 18f * dt);
                return;
            }

            // Continuous breathing & battle stance sway (so enemies NEVER look frozen!)
            float breath = Mathf.Sin(_phase);
            float breath2 = Mathf.Sin(_phase * 0.5f);
            if (_type == LankaEnemyType.Sentinel)
            {
                // Alert guard stance + subtle trident ready bounce
                mPos.y += Mathf.Abs(breath) * (0.04f + 0.09f * _moveBlend);
                mRot.x = -6f * _moveBlend + breath * 2.5f;
                mRot.y = breath2 * (3.5f + 5.5f * _moveBlend);
                mRot.z = breath * (3f + 4f * _moveBlend);
                lRot = new Vector3(14f + breath * (6f + 22f * _moveBlend), 0f, 10f); // Shield brace
                rRot = new Vector3(-10f - breath * (8f + 28f * _moveBlend), 0f, -8f); // Trident pump
                hRot = new Vector3(breath * 4f, 0f, breath2 * 10f);
            }
            else if (_type == LankaEnemyType.Mayavi)
            {
                // Mystic floating warlock sway
                mRot.x = -8f * _moveBlend + breath * 4f;
                mRot.y = breath2 * 7f;
                lRot = new Vector3(-18f + breath * 14f, 0f, 18f + breath2 * 8f);
                rRot = new Vector3(-18f - breath * 14f, 0f, -18f - breath2 * 8f);
                hRot = new Vector3(6f + breath * 5f, 0f, -breath2 * 12f);
            }
            else // SamudraAsura — heavy hulk breathing & waddling stomp!
            {
                mPos.y += Mathf.Abs(breath) * (0.05f + 0.14f * _moveBlend);
                mScale.z = _modelBaseScale.z * (1f + breath * 0.025f);
                mRot.x = -8f * _moveBlend + breath * 3f;
                mRot.y = breath * (4f + 8f * _moveBlend);
                mRot.z = breath * (3f + 6f * _moveBlend);
                lRot = new Vector3(8f + breath * (10f + 24f * _moveBlend), 0f, 8f);
                rRot = new Vector3(-12f - breath * (10f + 22f * _moveBlend), 0f, -10f);
                hRot = new Vector3(breath * 5f, 0f, -breath * 6f);
            }

            // Override with dramatic expressive state poses!
            if (_state == LankaAnimState.Windup)
            {
                float u = Mathf.Clamp01(_stateTime / 0.45f);
                if (_type == LankaEnemyType.Sentinel)
                {
                    mRot += new Vector3(14f * u, 0f, -22f * u);
                    rRot = new Vector3(72f * u, 0f, -18f * u); // Pull trident way back & up!
                    lRot = new Vector3(36f * u, 0f, 22f * u);  // Raise buckler
                    hRot = new Vector3(-12f * u, 0f, 18f * u);
                }
                else if (_type == LankaEnemyType.Mayavi)
                {
                    mPos.y += 0.28f * u;
                    mRot += new Vector3(14f * u, 0f, 0f);
                    lRot = new Vector3(105f * u, 0f, 28f * u); // Raise both arms high channeling storm!
                    rRot = new Vector3(105f * u, 0f, -28f * u);
                    hRot = new Vector3(-16f * u, 0f, 0f);
                }
                else
                {
                    // Giant rears back hoisting anchor-club high overhead!
                    mPos.y += 0.16f * u;
                    mRot += new Vector3(18f * u, 0f, -16f * u);
                    lRot = new Vector3(95f * u, 0f, 22f * u);
                    rRot = new Vector3(122f * u, 0f, -14f * u);
                    hRot = new Vector3(-18f * u, 0f, 12f * u);
                }
            }
            else if (_state == LankaAnimState.Strike)
            {
                float u = Mathf.Clamp01(_stateTime / 0.18f);
                if (_type == LankaEnemyType.Sentinel)
                {
                    mRot += new Vector3(-22f * u, 0f, 28f * u);
                    rRot = new Vector3(-68f * u, 0f, 16f * u); // Thrust trident hard forward!
                    lRot = new Vector3(24f * u, 0f, 34f * u);
                    hRot = new Vector3(14f * u, 0f, -16f * u);
                }
                else if (_type == LankaEnemyType.Mayavi)
                {
                    mPos.y -= 0.12f * u;
                    mRot += new Vector3(-18f * u, 0f, 0f);
                    lRot = new Vector3(-62f * u, 0f, -12f * u); // Cast downward bolt!
                    rRot = new Vector3(-62f * u, 0f, 12f * u);
                    hRot = new Vector3(18f * u, 0f, 0f);
                }
                else
                {
                    // Colossal forward slam!
                    mRot += new Vector3(-28f * u, 0f, 18f * u);
                    lRot = new Vector3(-64f * u, 0f, -14f * u);
                    rRot = new Vector3(-86f * u, 0f, 10f * u);
                    hRot = new Vector3(22f * u, 0f, -10f * u);
                }
            }
            else if (_state == LankaAnimState.Hit)
            {
                float snap = Mathf.Sin(Mathf.Clamp01(_stateTime / 0.24f) * Mathf.PI);
                mRot += new Vector3(18f * snap, 10f * snap, 0f);
                lRot = new Vector3(36f * snap, 0f, 24f * snap);
                rRot = new Vector3(36f * snap, 0f, -24f * snap);
                hRot = new Vector3(-20f * snap, 0f, 0f);
                if (_stateTime >= 0.24f) _state = LankaAnimState.Idle;
            }
            else if (_state == LankaAnimState.Stun)
            {
                float wob = Mathf.Sin(_stateTime * 11f);
                mRot += new Vector3(12f, wob * 12f, wob * 8f);
                hRot = new Vector3(-14f, wob * 18f, wob * 22f);
                lRot = new Vector3(28f, 0f, 22f + wob * 10f);
                rRot = new Vector3(24f, 0f, -22f - wob * 10f);
            }

            // Crisp micro-squash punch when hit
            if (_hitFlash > 0f)
            {
                float p = _hitFlash / 0.28f;
                mScale.x *= 1f + p * 0.10f;
                mScale.y *= 1f + p * 0.10f;
                mScale.z *= 1f - p * 0.08f;
            }

            float lerpSpeed = (_state == LankaAnimState.Strike || _state == LankaAnimState.Hit) ? 24f : 10f;
            Apply(mPos, mRot, mScale, hRot, lRot, rRot, Mathf.Clamp01(lerpSpeed * dt));
        }

        private void Apply(Vector3 mPos, Vector3 mRot, Vector3 mScale, Vector3 hRot, Vector3 lRot, Vector3 rRot, float k)
        {
            _model.localPosition = Vector3.Lerp(_model.localPosition, mPos, k);
            _model.localRotation = Quaternion.Slerp(_model.localRotation, _modelBaseRot * Quaternion.Euler(mRot), k);
            _model.localScale = Vector3.Lerp(_model.localScale, mScale, k);
            if (_head != null) _head.localRotation = Quaternion.Slerp(_head.localRotation, _headBaseRot * Quaternion.Euler(hRot), k);
            if (_armL != null) _armL.localRotation = Quaternion.Slerp(_armL.localRotation, _armLBaseRot * Quaternion.Euler(lRot), k);
            if (_armR != null) _armR.localRotation = Quaternion.Slerp(_armR.localRotation, _armRBaseRot * Quaternion.Euler(rRot), k);
        }

        private static Transform FindPart(Transform root, string tok)
        {
            if (root == null) return null;
            if (root.name.Contains(tok)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var h = FindPart(root.GetChild(i), tok);
                if (h != null) return h;
            }
            return null;
        }
    }
}
