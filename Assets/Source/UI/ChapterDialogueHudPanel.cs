using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Source.Combat;
using Source.Interaction;
using Source.Player;
using Source.Quests;

namespace Source.UI
{
    public class ChapterDialogueHudPanel : MonoBehaviour
    {
        [Header("Dialogue UI")]
        [SerializeField] private GameObject _dialoguePanel;
        [SerializeField] private TMP_Text _speakerText;
        [SerializeField] private TMP_Text _dialogueBodyText;
        [SerializeField] private TMP_Text _nextHintText;
        [SerializeField] private Button _nextButton;

        [Header("Notification Toast UI")]
        [SerializeField] private GameObject _toastPanel;
        [SerializeField] private TMP_Text _toastText;
        [SerializeField] private float _toastDuration = 3.2f;

        private string[] _activeLines;
        private int _lineIndex;
        private int _openedFrame = -1;
        private Action _onCompletedCallback;
        private float _toastHideTime;

        private PlayerController _playerControllerComponent;
        private CameraController _cameraControllerComponent;
        private PlayerCombat _playerCombatComponent;
        private InteractionController _interactionControllerComponent;
        private bool _hadControlPaused;

        public static event Action<bool> OnDialogueStateChanged;

        public bool IsDialogueOpen => _dialoguePanel != null && _dialoguePanel.activeSelf;

        private void Awake()
        {
            ResolveVisualReferences();

            if (_dialoguePanel != null) _dialoguePanel.SetActive(false);
            if (_toastPanel != null) _toastPanel.SetActive(false);

            if (_nextButton != null)
            {
                _nextButton.onClick.AddListener(AdvanceLine);
            }
        }

        private void OnEnable()
        {
            DialogueSequenceInteractable.OnDialogueRequested += OnDialogueRequested;
            MultiStepObjectiveTracker.OnStatusNotification += ShowToast;
            InteractableVfxFeedback.OnStatusMessage += ShowToast;
            MobileInputController.OnInteractRequested += OnMobileAdvanceRequested;
        }

        private void OnDisable()
        {
            DialogueSequenceInteractable.OnDialogueRequested -= OnDialogueRequested;
            MultiStepObjectiveTracker.OnStatusNotification -= ShowToast;
            InteractableVfxFeedback.OnStatusMessage -= ShowToast;
            MobileInputController.OnInteractRequested -= OnMobileAdvanceRequested;
            RestorePlayerControls();
            OnDialogueStateChanged?.Invoke(false);
        }

        private void Update()
        {
            if (_toastPanel != null && _toastPanel.activeSelf && Time.unscaledTime >= _toastHideTime)
            {
                _toastPanel.SetActive(false);
            }

            if (!IsDialogueOpen) return;
            if (Time.frameCount == _openedFrame) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                AdvanceLine();
            }
        }

        private void ResolveVisualReferences()
        {
            if (_dialoguePanel == null)
            {
                Transform t = transform.Find("SafeArea/DialoguePanel");
                if (t != null) _dialoguePanel = t.gameObject;
            }

            if (_speakerText == null)
            {
                Transform t = transform.Find("SafeArea/DialoguePanel/SpeakerName");
                if (t != null) _speakerText = t.GetComponent<TMP_Text>();
            }

            if (_dialogueBodyText == null)
            {
                Transform t = transform.Find("SafeArea/DialoguePanel/DialogueBody");
                if (t != null) _dialogueBodyText = t.GetComponent<TMP_Text>();
            }

            if (_nextHintText == null)
            {
                Transform t = transform.Find("SafeArea/DialoguePanel/NextButton/NextLabel");
                if (t != null) _nextHintText = t.GetComponent<TMP_Text>();
            }

            if (_nextButton == null)
            {
                Transform t = transform.Find("SafeArea/DialoguePanel/NextButton");
                if (t != null) _nextButton = t.GetComponent<Button>();
            }

            if (_toastPanel == null)
            {
                Transform t = transform.Find("SafeArea/ToastBanner");
                if (t != null) _toastPanel = t.gameObject;
            }

            if (_toastText == null)
            {
                Transform t = transform.Find("SafeArea/ToastBanner/ToastText");
                if (t != null) _toastText = t.GetComponent<TMP_Text>();
            }
        }

        private void OnDialogueRequested(string speakerName, string[] lines, Action onFinished)
        {
            if (lines == null || lines.Length == 0)
            {
                onFinished?.Invoke();
                return;
            }

            _activeLines = lines;
            _lineIndex = 0;
            _openedFrame = Time.frameCount;
            _onCompletedCallback = onFinished;

            if (_speakerText != null) _speakerText.text = speakerName;
            if (_dialoguePanel != null) _dialoguePanel.SetActive(true);
            OnDialogueStateChanged?.Invoke(true);

            PausePlayerControls();
            RefreshDialogueText();
        }

        private void OnMobileAdvanceRequested()
        {
            if (!IsDialogueOpen || Time.frameCount == _openedFrame) return;
            AdvanceLine();
        }

        public void AdvanceLine()
        {
            if (!IsDialogueOpen || _activeLines == null) return;

            _lineIndex++;
            if (_lineIndex < _activeLines.Length)
            {
                RefreshDialogueText();
                return;
            }

            CloseDialogue();
        }

        private void RefreshDialogueText()
        {
            if (_dialogueBodyText != null && _activeLines != null && _lineIndex < _activeLines.Length)
            {
                _dialogueBodyText.text = _activeLines[_lineIndex];
            }

            if (_nextHintText != null && _activeLines != null)
            {
                bool isLast = _lineIndex >= _activeLines.Length - 1;
                _nextHintText.text = isLast ? "Finish  [E / Click]" : "Continue  [E / Click]";
            }
        }

        private void CloseDialogue()
        {
            if (_dialoguePanel != null) _dialoguePanel.SetActive(false);
            OnDialogueStateChanged?.Invoke(false);

            Action callback = _onCompletedCallback;
            _activeLines = null;
            _onCompletedCallback = null;

            RestorePlayerControls();
            callback?.Invoke();
        }

        public void ShowToast(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (_toastPanel == null || _toastText == null) return;

            _toastText.text = message;
            _toastPanel.SetActive(true);
            _toastHideTime = Time.unscaledTime + _toastDuration;
        }

        private void PausePlayerControls()
        {
            if (_hadControlPaused) return;

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                _playerControllerComponent = player.GetComponent<PlayerController>();
                _playerCombatComponent = player.GetComponent<PlayerCombat>();
                _interactionControllerComponent = player.GetComponent<InteractionController>();
                if (_playerControllerComponent != null) _playerControllerComponent.enabled = false;
                if (_playerCombatComponent != null) _playerCombatComponent.enabled = false;
                if (_interactionControllerComponent != null) _interactionControllerComponent.enabled = false;
            }

            _cameraControllerComponent = FindAnyObjectByType<CameraController>();
            if (_cameraControllerComponent != null) _cameraControllerComponent.enabled = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _hadControlPaused = true;
        }

        private void RestorePlayerControls()
        {
            if (!_hadControlPaused) return;

            if (_playerControllerComponent != null) _playerControllerComponent.enabled = true;
            if (_playerCombatComponent != null) _playerCombatComponent.enabled = true;
            if (_interactionControllerComponent != null) _interactionControllerComponent.enabled = true;
            if (_cameraControllerComponent != null) _cameraControllerComponent.enabled = true;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            _hadControlPaused = false;
        }
    }
}
