using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Source.Combat;
using Source.Player;
using Source.Quests;

namespace Source.UI
{
    public class Chapter5FinalArrowCinematic : MonoBehaviour
    {
        private bool _playing;
        private Projectile _arrow;
        private float _previousScale;
        private CameraController _cameraController;
        private bool _cameraWasEnabled;
        private PlayerCombat _combat;
        private bool _combatWasEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            Install(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install(scene);

        private static void Install(Scene scene)
        {
            if (scene.name != "Chapter5_Forest" || FindAnyObjectByType<Chapter5FinalArrowCinematic>() != null)
                return;
            var obj = new GameObject("Chapter 5 Final Arrow Cinematic");
            SceneManager.MoveGameObjectToScene(obj, scene);
            obj.AddComponent<Chapter5FinalArrowCinematic>();
        }

        private void OnEnable() => Projectile.OnLethalArrow += OnLethalArrow;

        private void OnDisable()
        {
            Projectile.OnLethalArrow -= OnLethalArrow;
            Restore();
        }

        private void OnLethalArrow(Projectile arrow, Health target, Vector3 point)
        {
            if (_playing || Time.timeScale <= 0f || Camera.main == null) return;
            var player = arrow.Owner != null ? arrow.Owner.GetComponent<PlayerCombat>() : null;
            if (player == null) return;
            foreach (var tracker in FindObjectsByType<MultiStepObjectiveTracker>())
            {
                if (!tracker.IsFinalEnemy(target)) continue;
                _playing = true;
                _arrow = arrow;
                _previousScale = CombatHitVfxController.StableScale;
                _combat = player;
                _combatWasEnabled = player.enabled;
                _cameraController = Camera.main.GetComponent<CameraController>();
                _cameraWasEnabled = _cameraController != null && _cameraController.enabled;
                if (_cameraController != null) _cameraController.enabled = false;
                player.enabled = false;
                arrow.HoldForFinisher(target, point);
                CombatHitVfxController.Instance.BeginArrowReplay();
                StartCoroutine(Play(arrow, target, point, Camera.main.transform));
                return;
            }
        }

        private IEnumerator Play(Projectile arrow, Health target, Vector3 point, Transform camera)
        {
            Vector3 flight = point - arrow.LaunchPosition;
            Vector3 forward = flight.sqrMagnitude > .001f ? flight.normalized : arrow.transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            if (side.sqrMagnitude < .01f) side = Vector3.right;
            Vector3 start = point - forward * Mathf.Min(12f, flight.magnitude);
            Vector3 chest = target.transform.position + Vector3.up * 1.35f;
            float duration = Mathf.Clamp(flight.magnitude / 5f, .45f, 1.45f);
            for (float elapsed = 0; elapsed < duration && arrow != null && camera != null;
                 elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f))
            {
                float t = elapsed / duration;
                float pan = Mathf.SmoothStep(0f, 1f, t);
                Vector3 position = Vector3.Lerp(start, point, t);
                arrow.transform.position = position;
                Vector3 focus = Vector3.Lerp(position, chest, pan * pan * .55f);
                Vector3 offset = side * Mathf.Lerp(1.3f, 1.85f, pan)
                    - forward * Mathf.Lerp(.35f, 2.65f, pan) + Vector3.up * Mathf.Lerp(.18f, .68f, pan);
                if (Physics.SphereCast(focus, .09f, offset.normalized, out RaycastHit hit,
                    offset.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && target != null && !hit.transform.IsChildOf(target.transform))
                    offset = offset.normalized * Mathf.Max(.35f, hit.distance - .12f);
                camera.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
                yield return null;
            }

            if (_arrow != null)
            {
                Projectile finishingArrow = _arrow;
                _arrow = null;
                finishingArrow.FinishArrow();
            }
            if (camera != null)
            {
                DivineCombatVfxRuntime.Instance.SpawnLightningBeamStrike(point + Vector3.up * 12f + side * 1.6f,
                    point, new Color(.65f, .9f, 1f), new Color(1f, .78f, .32f), .22f, .48f, true, true);
                AudioClip thunder = Resources.Load<AudioClip>("VFX/GuardianThunder");
                if (thunder != null) AudioSource.PlayClipAtPoint(thunder, camera.position, .85f);
                Vector3 initial = camera.position;
                for (float elapsed = 0; elapsed < .48f && camera != null;
                     elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f))
                {
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / .48f);
                    camera.position = initial + (side * .75f - forward * .8f + Vector3.up * .25f) * t;
                    camera.LookAt(Vector3.Lerp(point, chest, .55f + .45f * t));
                    yield return null;
                }
            }
            Restore();
        }

        private void Restore()
        {
            if (!_playing) return;
            _playing = false;
            Time.timeScale = _previousScale;
            if (_arrow != null)
            {
                Projectile arrow = _arrow;
                _arrow = null;
                arrow.FinishArrow();
            }
            if (_cameraController != null) _cameraController.enabled = _cameraWasEnabled;
            if (_combat != null) _combat.enabled = _combatWasEnabled;
        }
    }
}
