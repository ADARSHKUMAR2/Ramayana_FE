using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Source.Combat;
using Source.Enemies;
using Source.Player;

namespace Source.UI
{
    /// <summary>
    /// Plays brief slow-motion cinematic camera shots when a Rakshasa begins charging
    /// Lord Rama or fires a Demon Agni Bolt toward him, displaying an on-screen prompt
    /// instructing the player to press [G] to raise the Divine Guard shield.
    /// </summary>
    public class RakshasaThreatCinematicController : MonoBehaviour
    {
        private const float ChargeShotTimeScale = 0.28f;
        private const float ChargeShotDuration = 1.45f;
        private const float ChargeShotCooldown = 22f;

        private const float BoltShotTimeScale = 0.18f;
        private const float BoltShotDuration = 1.85f;
        private const float BoltShotCooldown = 14f;

        private static RakshasaThreatCinematicController _instance;

        private bool _isPlaying;
        private bool _isDialogueOpen;
        private float _previousScale = 1f;
        private float _nextChargeShotTime;
        private float _nextBoltShotTime;

        private CameraController _cameraController;
        private bool _cameraWasEnabled;
        private PlayerCombat _playerCombat;

        private GameObject _overlayCanvasGo;
        private CanvasGroup _overlayGroup;
        private TMP_Text _titleText;
        private TMP_Text _hintText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            EnsureInstalled(SceneManager.GetActiveScene());
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_instance != null)
            {
                _instance.ResetSceneCooldowns();
                _instance.RestoreState();
            }
            EnsureInstalled(scene);
        }

        private static void EnsureInstalled(Scene scene)
        {
            if (!scene.IsValid() || scene.name == "MainMenu") return;
            if (_instance != null) return;

            GameObject go = new GameObject("RakshasaThreatCinematicController");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<RakshasaThreatCinematicController>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            BuildOverlayCanvas();
        }

        private void OnEnable()
        {
            RakshasaCombatAI.OnRakshasaChargeStarted += HandleRakshasaChargeStarted;
            RakshasaCombatAI.OnRakshasaBoltFired += HandleRakshasaBoltFired;
            ChapterDialogueHudPanel.OnDialogueStateChanged += HandleDialogueStateChanged;
        }

        private void OnDisable()
        {
            RakshasaCombatAI.OnRakshasaChargeStarted -= HandleRakshasaChargeStarted;
            RakshasaCombatAI.OnRakshasaBoltFired -= HandleRakshasaBoltFired;
            ChapterDialogueHudPanel.OnDialogueStateChanged -= HandleDialogueStateChanged;
            RestoreState();
        }

        private void HandleDialogueStateChanged(bool isOpen)
        {
            _isDialogueOpen = isOpen;
        }

        private void ResetSceneCooldowns()
        {
            _nextChargeShotTime = 0f;
            _nextBoltShotTime = 0f;
        }

        private void HandleRakshasaChargeStarted(RakshasaCombatAI rakshasa, Transform playerTarget)
        {
            if (!CanTriggerCinematic(rakshasa, playerTarget)) return;
            if (Time.unscaledTime < _nextChargeShotTime) return;

            _nextChargeShotTime = Time.unscaledTime + ChargeShotCooldown;
            StartCoroutine(PlayChargeSlowShotRoutine(rakshasa.transform, playerTarget));
        }

        private void HandleRakshasaBoltFired(RakshasaCombatAI rakshasa, Transform boltTransform)
        {
            Transform playerTarget = FindPlayerTransform();
            if (!CanTriggerCinematic(rakshasa, playerTarget)) return;
            if (boltTransform == null || Time.unscaledTime < _nextBoltShotTime) return;

            _nextBoltShotTime = Time.unscaledTime + BoltShotCooldown;
            StartCoroutine(PlayIncomingFireSlowShotRoutine(rakshasa.transform, boltTransform, playerTarget));
        }

        private bool CanTriggerCinematic(RakshasaCombatAI rakshasa, Transform playerTarget)
        {
            if (_isPlaying || _isDialogueOpen || rakshasa == null || playerTarget == null) return false;
            if (Camera.main == null || Time.timeScale <= 0f) return false;

            Health playerHealth = playerTarget.GetComponent<Health>();
            if (playerHealth != null && playerHealth.IsDefeated) return false;

            return true;
        }

        private IEnumerator PlayChargeSlowShotRoutine(Transform rakshasa, Transform player)
        {
            BeginSlowShot(ChargeShotTimeScale,
                "RAKSHASA ASSAULT",
                Touchscreen.current != null
                    ? "Tap  GUARD  to raise Divine Shield or  FIRE  to strike"
                    : "Press  [G]  to raise Divine Shield or  [Left Click]  to strike",
                new Color(1.0f, 0.72f, 0.30f, 1f));

            Transform cam = Camera.main != null ? Camera.main.transform : null;
            float elapsed = 0f;

            while (elapsed < ChargeShotDuration && rakshasa != null && player != null && cam != null)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(elapsed / ChargeShotDuration);
                float smooth = Mathf.SmoothStep(0f, 1f, t);

                Vector3 toRakshasa = rakshasa.position - player.position;
                toRakshasa.y = 0f;
                Vector3 dir = toRakshasa.sqrMagnitude > 0.01f ? toRakshasa.normalized : player.forward;
                Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;

                Vector3 focus = Vector3.Lerp(
                    rakshasa.position + Vector3.up * 1.35f,
                    Vector3.Lerp(player.position, rakshasa.position, 0.55f) + Vector3.up * 1.35f,
                    smooth);

                Vector3 offset = side * Mathf.Lerp(3.2f, 2.4f, smooth)
                    - dir * Mathf.Lerp(2.8f, 4.2f, smooth)
                    + Vector3.up * Mathf.Lerp(0.85f, 1.30f, smooth);

                PositionCameraSafely(cam, focus, offset, player, rakshasa);
                yield return null;
            }

            RestoreState();
        }

        private IEnumerator PlayIncomingFireSlowShotRoutine(Transform rakshasa, Transform bolt, Transform player)
        {
            bool usingGamepad = Gamepad.current != null && Keyboard.current == null;
            string guardKey = Touchscreen.current != null ? "GUARD" : (usingGamepad ? "[LB]" : "[G]");

            BeginSlowShot(BoltShotTimeScale,
                "INCOMING DEMON FIRE!",
                $"Press  {guardKey}  now to enable Divine Shield and block the attack!",
                new Color(1.0f, 0.38f, 0.22f, 1f));

            Transform cam = Camera.main != null ? Camera.main.transform : null;
            float elapsed = 0f;
            bool shieldRaisedDuringShot = false;

            while (elapsed < BoltShotDuration && player != null && cam != null)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(elapsed / BoltShotDuration);
                float smooth = Mathf.SmoothStep(0f, 1f, t);

                if (_playerCombat != null && _playerCombat.IsGuarding && !shieldRaisedDuringShot)
                {
                    shieldRaisedDuringShot = true;
                    if (_titleText != null)
                    {
                        _titleText.text = "DIVINE SHIELD ENABLED!";
                        _titleText.color = new Color(0.45f, 1.0f, 0.65f, 1f);
                    }
                    if (_hintText != null)
                    {
                        _hintText.text = "Divine Guard will deflect the incoming Demon Agni Bolt!";
                    }
                    // Speed up remaining tail so player immediately sees the block land
                    Time.timeScale = 0.65f;
                }

                Vector3 threatPos = bolt != null
                    ? bolt.position
                    : (rakshasa != null ? rakshasa.position + Vector3.up * 1.4f : player.position + player.forward * 5f);
                Vector3 playerChest = player.position + Vector3.up * 1.25f;

                Vector3 toThreat = threatPos - playerChest;
                toThreat.y = 0f;
                Vector3 dir = toThreat.sqrMagnitude > 0.01f ? toThreat.normalized : player.forward;
                Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;

                Vector3 focus = Vector3.Lerp(threatPos, playerChest, 0.42f + smooth * 0.35f);
                Vector3 offset = side * Mathf.Lerp(2.8f, 2.2f, smooth)
                    - dir * Mathf.Lerp(2.5f, 3.6f, smooth)
                    + Vector3.up * Mathf.Lerp(0.95f, 1.25f, smooth);

                PositionCameraSafely(cam, focus, offset, player, rakshasa);

                if (bolt == null && elapsed > 0.45f)
                {
                    break;
                }

                yield return null;
            }

            RestoreState();
        }

        private void BeginSlowShot(float slowScale, string title, string hint, Color accentColor)
        {
            _isPlaying = true;
            _previousScale = Time.timeScale;
            Time.timeScale = slowScale;

            if (Camera.main != null)
            {
                _cameraController = Camera.main.GetComponent<CameraController>();
                _cameraWasEnabled = _cameraController != null && _cameraController.enabled;
                if (_cameraController != null) _cameraController.enabled = false;
            }

            Transform player = FindPlayerTransform();
            _playerCombat = player != null ? player.GetComponent<PlayerCombat>() : null;

            if (_titleText != null)
            {
                _titleText.text = title;
                _titleText.color = accentColor;
            }
            if (_hintText != null) _hintText.text = hint;
            if (_overlayCanvasGo != null) _overlayCanvasGo.SetActive(true);
            if (_overlayGroup != null) _overlayGroup.alpha = 1f;
        }

        private void RestoreState()
        {
            if (!_isPlaying) return;
            _isPlaying = false;

            Time.timeScale = _previousScale > 0.01f ? _previousScale : 1f;

            if (_cameraController != null)
            {
                _cameraController.enabled = _cameraWasEnabled;
                _cameraController = null;
            }

            if (_overlayGroup != null) _overlayGroup.alpha = 0f;
            if (_overlayCanvasGo != null) _overlayCanvasGo.SetActive(false);
        }

        private static void PositionCameraSafely(Transform cam, Vector3 focus, Vector3 offset, Transform player, Transform enemy)
        {
            Vector3 desiredOffset = offset;
            if (desiredOffset.sqrMagnitude > 0.01f &&
                Physics.SphereCast(focus, 0.16f, desiredOffset.normalized, out RaycastHit hit,
                    desiredOffset.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                bool hitActor = (player != null && hit.transform.IsChildOf(player))
                    || (enemy != null && hit.transform.IsChildOf(enemy));
                if (!hitActor)
                {
                    desiredOffset = desiredOffset.normalized * Mathf.Max(0.8f, hit.distance - 0.15f);
                }
            }

            Vector3 camPos = focus + desiredOffset;
            cam.SetPositionAndRotation(camPos, Quaternion.LookRotation((focus - camPos).normalized, Vector3.up));
        }

        private static Transform FindPlayerTransform()
        {
            GameObject player = GameObject.FindWithTag("Player");
            return player != null ? player.transform : null;
        }

        private void BuildOverlayCanvas()
        {
            _overlayCanvasGo = new GameObject("RakshasaThreatCinematicCanvas");
            _overlayCanvasGo.transform.SetParent(transform, false);

            Canvas canvas = _overlayCanvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 160;

            CanvasScaler scaler = _overlayCanvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _overlayGroup = _overlayCanvasGo.AddComponent<CanvasGroup>();
            _overlayGroup.alpha = 0f;
            _overlayGroup.blocksRaycasts = false;
            _overlayGroup.interactable = false;

            CreateLetterboxBar("TopLetterbox", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -68f), Vector2.zero);
            CreateLetterboxBar("BottomLetterbox", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 118f));

            GameObject titleGo = new GameObject("ThreatTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(_overlayCanvasGo.transform, false);
            RectTransform titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0f);
            titleRt.anchorMax = new Vector2(0.5f, 0f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = new Vector2(0f, 76f);
            titleRt.sizeDelta = new Vector2(1100f, 44f);
            _titleText = titleGo.GetComponent<TextMeshProUGUI>();
            _titleText.fontSize = 30f;
            _titleText.fontStyle = FontStyles.Bold;
            _titleText.alignment = TextAlignmentOptions.Center;
            _titleText.raycastTarget = false;

            GameObject hintGo = new GameObject("ShieldSuggestionText", typeof(RectTransform), typeof(TextMeshProUGUI));
            hintGo.transform.SetParent(_overlayCanvasGo.transform, false);
            RectTransform hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0.5f);
            hintRt.anchoredPosition = new Vector2(0f, 34f);
            hintRt.sizeDelta = new Vector2(1300f, 40f);
            _hintText = hintGo.GetComponent<TextMeshProUGUI>();
            _hintText.fontSize = 24f;
            _hintText.fontStyle = FontStyles.Bold;
            _hintText.color = new Color(0.98f, 0.94f, 0.84f, 1f);
            _hintText.alignment = TextAlignmentOptions.Center;
            _hintText.raycastTarget = false;

            _overlayCanvasGo.SetActive(false);
        }

        private void CreateLetterboxBar(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject bar = new GameObject(name, typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(_overlayCanvasGo.transform, false);
            RectTransform rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = bar.GetComponent<Image>();
            img.color = new Color(0.03f, 0.02f, 0.02f, 0.88f);
            img.raycastTarget = false;
        }
    }
}
