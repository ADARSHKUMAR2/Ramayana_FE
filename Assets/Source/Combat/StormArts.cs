using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Source.Combat
{
    // Combat doesn't depend on the enemies assembly. Scenery and companions are never targets.
    public interface IStormTarget { }

    public partial class PlayerCombat
    {
        [Header("Storm arts")]
        [SerializeField, Min(1)] private float _vayuCooldown = 15;
        [SerializeField, Min(1)] private float _vajraCooldown = 9;
        [SerializeField, Min(1)] private float _windRadius = 5;
        private float _nextWind, _nextChain, _drawStart;
        private Coroutine _skyDraw;
        public bool DrawingSky => _skyDraw != null;
        public float SkyLift => DrawingSky ? Mathf.SmoothStep(0, 1, (Time.time - _drawStart) / .45f) : 0;
        public float WindCooldown => _vayuCooldown;
        public float ChainCooldown => _vajraCooldown;
        public float WindRemaining => Mathf.Max(0, _nextWind - Time.time);
        public float ChainRemaining => Mathf.Max(0, _nextChain - Time.time);
        public bool HasStormArts { get; private set; }
        public bool CanUseStormArts => HasStormArts && isActiveAndEnabled && Time.timeScale > 0 &&
            _playerHealth && !_playerHealth.IsDefeated && !IsGuarding && !DrawingSky && !IsExecutingAstra && !IsDrawingSpecialArrow;

        private void CheckSkyInput()
        {
            if (!HasStormArts || Keyboard.current == null) return;
            if (Keyboard.current.vKey.wasPressedThisFrame) CastVayu();
            if (Keyboard.current.cKey.wasPressedThisFrame) CastVajra();
        }

        private static bool Hostile(Health h) => h && h.isActiveAndEnabled && !h.IsDefeated &&
            !h.IsInvulnerable && h.GetComponent<IStormTarget>() != null;

        private Health SelectThreat()
        {
            Health best = null;
            float score = float.PositiveInfinity;
            var ray = _mainCameraComponent ? GetAimRay() : new Ray(transform.position, transform.forward);
            foreach (var h in FindObjectsByType<Health>())
            {
                if (!Hostile(h)) continue;
                var delta = h.transform.position - transform.position;
                if (delta.sqrMagnitude > 900) continue;
                var toward = (h.transform.position + Vector3.up - ray.origin).normalized;
                float cost = delta.magnitude + (IsAiming ? 100 : 6) * (1 - Vector3.Dot(toward, ray.direction));
                if (cost >= score) continue;
                best = h;
                score = cost;
            }
            return best;
        }

        // A ready art still casts when no hostile can be locked onto.
        private Vector3 FreeCastPoint(bool ground)
        {
            Vector3 pos = transform.position;
            Ray ray = IsAiming && _mainCameraComponent
                ? GetAimRay()
                : new Ray(pos + Vector3.up * 1.3f, transform.forward);
            Vector3 point = ray.GetPoint(14f);
            float nearest = IsAiming ? 30f : 14f;
            foreach (var hit in Physics.RaycastAll(ray, nearest, _aimMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= nearest || hit.collider.transform.IsChildOf(transform) ||
                    Vector3.Dot(hit.point - pos, ray.direction) <= 0) continue;
                nearest = hit.distance;
                point = hit.point;
            }
            if (!ground) return point;

            // Keep the funnel rooted on slopes even when aiming into the sky.
            point.y = pos.y;
            if (Physics.Raycast(point + Vector3.up * 3, Vector3.down, out var floor,
                12f, _aimMask, QueryTriggerInteraction.Ignore)) point = floor.point;
            return point;
        }

        public void CastVayu()
        {
            if (!CanUseStormArts || WindRemaining > 0) return;
            var target = SelectThreat();
            _drawStart = Time.time;
            _nextWind = Time.time + _vayuCooldown;
            _skyDraw = StartCoroutine(SkyArrow(target));
        }

        private void CancelSkyDraw()
        {
            if (!DrawingSky) return;
            StopCoroutine(_skyDraw);
            _skyDraw = null;
            if (TryGetComponent<RamaAnimationDriver>(out var driver)) driver.SetSkyAim(IsAiming);
        }

        private IEnumerator SkyArrow(Health target)
        {
            var fx = DivineCombatVfxRuntime.Instance;
            var tint = new Color(.24f,1,.74f);
            Vector3 center = target ? target.transform.position : FreeCastPoint(true);
            if (TryGetComponent<RamaAnimationDriver>(out var driver)) driver.SetSkyAim(true);
            fx.SpawnMandalaPulse(transform.position, tint, 3, .65f, transform);
            yield return new WaitForSeconds(.56f);
            _skyDraw = null;
            if (!_playerHealth || _playerHealth.IsDefeated) yield break;
            Vector3 origin = _arrowSpawnPoint ? _arrowSpawnPoint.position : transform.position + Vector3.up * 2;
            RaiseArrowFired();
            if (_cameraControllerComponent) _cameraControllerComponent.AddCombatPunch(.044f, 3, .28f);
            fx.SpawnLightningBeamStrike(origin, origin + Vector3.up * 20, Color.white, tint, .13f, .26f, false, false);
            if (target) center = target.transform.position;
            StormFunnel.Launch(center, _windRadius, tint, origin, _arrowPrefab);
        }

        public void CastVajra()
        {
            if (!CanUseStormArts || ChainRemaining > 0) return;
            var first = SelectThreat();
            _nextChain = Time.time + _vajraCooldown;
            StartCoroutine(Chain(first));
        }

        private IEnumerator Chain(Health next)
        {
            var all = FindObjectsByType<Health>();
            Vector3 origin = _arrowSpawnPoint ? _arrowSpawnPoint.position : transform.position + Vector3.up;
            var violet = new Color(.68f,.38f,1);
            RaiseArrowFired();
            if (!next)
            {
                DivineCombatVfxRuntime.Instance.SpawnLightningBeamStrike(origin, FreeCastPoint(false),
                    violet, Color.white, .16f, .26f, true, false);
                yield break;
            }
            for (int i = 0; i < 4 && next && _playerHealth && !_playerHealth.IsDefeated && isActiveAndEnabled; i++)
            {
                if (!Hostile(next)) yield break;
                var point = next.transform.position + Vector3.up * 1.3f;
                DivineCombatVfxRuntime.Instance.SpawnLightningBeamStrike(origin, point,
                    violet, Color.white, .16f, .26f, i == 0, false);
                next.TakeStrike(48 - i * 5, StrikeKind.Storm);
                origin = point;
                float distance = 12 * 12;
                Health closest = null;
                for (int j = 0; j < all.Length; j++)
                {
                    if (all[j] == next) all[j] = null;
                    if (!Hostile(all[j])) continue;
                    float sq = (all[j].transform.position + Vector3.up - point).sqrMagnitude;
                    if (sq >= distance) continue;
                    distance = sq;
                    closest = all[j];
                }
                next = closest;
                yield return new WaitForSeconds(.14f);
            }
        }

        internal static void WindTick(Vector3 center, float radius, Collider[] buffer)
        {
            int count = Physics.OverlapCapsuleNonAlloc(center - Vector3.up * 4, center + Vector3.up * 6,
                radius, buffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // Only the root character capsule counts, never weapon or limb colliders.
                if (!(buffer[i] is CharacterController controller) ||
                    !controller.TryGetComponent<Health>(out var h) || !Hostile(h)) continue;
                var delta = h.transform.position - center;
                if (Mathf.Abs(delta.y) > 6) continue;
                delta.y = 0;
                if (delta.sqrMagnitude > radius * radius) continue;
                controller.Move(-Vector3.ClampMagnitude(delta, .85f));
                h.TakeStrike(14, StrikeKind.Storm);
            }
        }
    }
}
