using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Source.Player;

namespace Source.Interaction
{
    /// <summary>
    /// Skill-based 2-stage Swayamvara bow challenge for Chapter 3 (The Bow of Mithila):
    /// Stage 1: Lift the Sacred Shiva Bow (Pinaka).
    /// Stage 2: String & Draw Pinaka at the golden sweet-spot.
    /// </summary>
    public class PinakaBowChallengeController : MonoBehaviour
    {
        public static event System.Action<QuestObjectiveId> OnPinakaChallengeCompleted;
        public static event System.Action<PinakaBowChallengeController, System.Action> OnPinakaReadyForBreakCutscene;

        [Header("References")]
        [SerializeField] private Interactable _interactable;
        [SerializeField] private Transform _pinakaBowVisual;
        [SerializeField] private QuestObjectiveId _objectiveId = QuestObjectiveId.CompletePinakaBowChallenge;

        public Transform PinakaBowVisual => _pinakaBowVisual;

        [Header("Challenge Tuning")]
        [SerializeField] private float _sweepSpeedStage1 = 1.45f;
        [SerializeField] private float _sweepSpeedStage2 = 1.95f;
        [SerializeField] private float _sweetSpotHalfWidth = 0.14f;

        public bool IsChallengeActive { get; private set; }
        public bool IsCompleted { get; private set; }
        public int CurrentStage { get; private set; }

        private GameObject _uiCanvasGo;
        private RectTransform _indicatorRect;
        private RectTransform _sweetSpotRect;
        private TMP_Text _titleText;
        private TMP_Text _instructionText;
        private TMP_Text _feedbackText;

        private PlayerController _playerController;
        private MonoBehaviour _playerCombat;
        private MonoBehaviour _cameraController;
        private float _cursorNorm = 0.5f;
        private float _direction = 1f;
        private float _sweetSpotCenter = 0.5f;
        private bool _awaitingInput;
        private float _inputReadyTime;

        private void Awake()
        {
            if (_interactable == null) _interactable = GetComponent<Interactable>();
        }

        private void OnEnable()
        {
            Interactable.OnInteracted += HandleInteracted;
        }

        private void OnDisable()
        {
            Interactable.OnInteracted -= HandleInteracted;
        }

        private void OnDestroy()
        {
            if (_uiCanvasGo != null) Destroy(_uiCanvasGo);
        }

        private void HandleInteracted(Interactable interacted)
        {
            if (IsCompleted || IsChallengeActive || interacted == null) return;
            if (_interactable != null && interacted != _interactable) return;

            StartChallenge();
        }

        public void StartChallenge()
        {
            if (IsCompleted || IsChallengeActive) return;

            IsChallengeActive = true;
            CurrentStage = 1;
            _cursorNorm = 0.15f;
            _direction = 1f;
            _sweetSpotCenter = 0.52f;
            _awaitingInput = true;
            _inputReadyTime = Time.unscaledTime + 0.22f;

            LockPlayer(true);
            BuildChallengeUi();
            RefreshStageUi();
        }

        private void Update()
        {
            if (!IsChallengeActive || !_awaitingInput) return;

            float speed = CurrentStage == 1 ? _sweepSpeedStage1 : _sweepSpeedStage2;
            _cursorNorm += _direction * speed * Time.deltaTime;
            if (_cursorNorm >= 1f)
            {
                _cursorNorm = 1f;
                _direction = -1f;
            }
            else if (_cursorNorm <= 0f)
            {
                _cursorNorm = 0f;
                _direction = 1f;
            }

            if (_indicatorRect != null)
            {
                float barWidth = 520f;
                _indicatorRect.anchoredPosition = new Vector2((_cursorNorm - 0.5f) * barWidth, 0f);
            }

            if (Time.unscaledTime >= _inputReadyTime && WasStrikePressed())
            {
                EvaluateAttempt();
            }
        }

        private void EvaluateAttempt()
        {
            bool hit = Mathf.Abs(_cursorNorm - _sweetSpotCenter) <= _sweetSpotHalfWidth;
            if (!hit)
            {
                if (_feedbackText != null)
                {
                    _feedbackText.text = "Steady your breath! Strike when the marker enters the golden seal.";
                    _feedbackText.color = new Color(1f, 0.55f, 0.38f, 1f);
                }
                return;
            }

            if (CurrentStage == 1)
            {
                CurrentStage = 2;
                _sweetSpotCenter = 0.62f;
                _cursorNorm = 0.1f;
                _direction = 1f;
                if (_pinakaBowVisual != null)
                {
                    _pinakaBowVisual.localPosition += Vector3.up * 0.25f;
                    _pinakaBowVisual.localRotation = Quaternion.Euler(0f, 0f, 12f);
                }
                RefreshStageUi();
                if (_feedbackText != null)
                {
                    _feedbackText.text = "Pinaka lifted! Now string and draw the Sacred Bow!";
                    _feedbackText.color = new Color(0.98f, 0.85f, 0.35f, 1f);
                }
                return;
            }

            StartCoroutine(CompleteChallengeRoutine());
        }

        private IEnumerator CompleteChallengeRoutine()
        {
            _awaitingInput = false;
            IsCompleted = true;

            if (_feedbackText != null)
            {
                _feedbackText.text = "SACRED SEAL UNLOCKED! Lord Rama raises Pinaka!";
                _feedbackText.color = new Color(0.45f, 1f, 0.65f, 1f);
            }

            SpawnDivineBurst();
            yield return new WaitForSecondsRealtime(0.45f);

            if (_uiCanvasGo != null)
            {
                Destroy(_uiCanvasGo);
                _uiCanvasGo = null;
            }

            if (OnPinakaReadyForBreakCutscene != null)
            {
                OnPinakaReadyForBreakCutscene.Invoke(this, FinishAfterCutscene);
            }
            else
            {
                if (_pinakaBowVisual != null)
                {
                    _pinakaBowVisual.localRotation = Quaternion.Euler(0f, 0f, -24f);
                }
                FinishAfterCutscene();
            }
        }

        private void FinishAfterCutscene()
        {
            IsChallengeActive = false;
            LockPlayer(false);
            OnPinakaChallengeCompleted?.Invoke(_objectiveId);
        }

        private void SpawnDivineBurst()
        {
            Vector3 pos = _pinakaBowVisual != null ? _pinakaBowVisual.position : transform.position + Vector3.up * 1.2f;
            GameObject lightGo = new GameObject("PinakaDivineFlash");
            lightGo.transform.position = pos;
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.82f, 0.30f, 1f);
            l.range = 14f;
            l.intensity = 9f;
            Destroy(lightGo, 1.2f);
        }

        private void LockPlayer(bool locked)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                if (_playerController == null) _playerController = player.GetComponent<PlayerController>();
                if (_playerCombat == null) _playerCombat = player.GetComponent("PlayerCombat") as MonoBehaviour;
                if (_playerController != null) _playerController.enabled = !locked;
                if (_playerCombat != null) _playerCombat.enabled = !locked;
            }

            if (_cameraController == null) _cameraController = FindAnyObjectByType<CameraController>();
            if (_cameraController != null) _cameraController.enabled = !locked;
        }

        private void RefreshStageUi()
        {
            if (_titleText != null)
            {
                _titleText.text = CurrentStage == 1
                    ? "STAGE 1 / 2  •  LIFT THE SACRED BOW PINAKA"
                    : "STAGE 2 / 2  •  STRING & DRAW PINAKA";
            }

            if (_sweetSpotRect != null)
            {
                float barWidth = 520f;
                _sweetSpotRect.anchoredPosition = new Vector2((_sweetSpotCenter - 0.5f) * barWidth, 0f);
                _sweetSpotRect.sizeDelta = new Vector2(_sweetSpotHalfWidth * 2f * barWidth, 34f);
            }
        }

        private static bool WasStrikePressed()
        {
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
            {
                return true;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                return true;
            }

            if (Touchscreen.current != null)
            {
                foreach (var touch in Touchscreen.current.touches)
                {
                    if (touch.press.wasPressedThisFrame)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void BuildChallengeUi()
        {
            if (_uiCanvasGo != null) return;

            _uiCanvasGo = new GameObject("PinakaBowChallengeUI");
            Canvas canvas = _uiCanvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 145;

            CanvasScaler scaler = _uiCanvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(_uiCanvasGo.transform, false);
            RectTransform pr = panel.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0.5f, 0.22f);
            pr.anchorMax = new Vector2(0.5f, 0.22f);
            pr.sizeDelta = new Vector2(640f, 200f);
            panel.GetComponent<Image>().color = new Color(0.08f, 0.05f, 0.04f, 0.90f);

            _titleText = CreateText("Title", panel.transform, new Vector2(0f, 64f), 22, new Color(0.98f, 0.82f, 0.36f, 1f));
            _instructionText = CreateText("Instruction", panel.transform, new Vector2(0f, 28f), 17, new Color(0.94f, 0.90f, 0.82f, 1f));
            _instructionText.text = Touchscreen.current != null
                ? "TAP THE SCREEN inside the golden zone"
                : "Press SPACE, LEFT CLICK, or TAP inside the golden zone";

            GameObject track = new GameObject("Track", typeof(RectTransform), typeof(Image));
            track.transform.SetParent(panel.transform, false);
            RectTransform tr = track.GetComponent<RectTransform>();
            tr.anchoredPosition = new Vector2(0f, -14f);
            tr.sizeDelta = new Vector2(520f, 28f);
            track.GetComponent<Image>().color = new Color(0.22f, 0.16f, 0.14f, 1f);

            GameObject sweet = new GameObject("SweetSpot", typeof(RectTransform), typeof(Image));
            sweet.transform.SetParent(track.transform, false);
            _sweetSpotRect = sweet.GetComponent<RectTransform>();
            sweet.GetComponent<Image>().color = new Color(0.96f, 0.74f, 0.20f, 0.88f);

            GameObject marker = new GameObject("Indicator", typeof(RectTransform), typeof(Image));
            marker.transform.SetParent(track.transform, false);
            _indicatorRect = marker.GetComponent<RectTransform>();
            _indicatorRect.sizeDelta = new Vector2(12f, 40f);
            marker.GetComponent<Image>().color = Color.white;

            _feedbackText = CreateText("Feedback", panel.transform, new Vector2(0f, -64f), 18, new Color(0.95f, 0.88f, 0.72f, 1f));
            _feedbackText.text = "Channel your focus...";
        }

        private static TMP_Text CreateText(string name, Transform parent, Vector2 pos, float size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(600f, 36f);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            return tmp;
        }
    }
}
