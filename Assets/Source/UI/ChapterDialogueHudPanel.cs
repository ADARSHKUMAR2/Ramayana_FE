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

        private bool _hasPendingChoice;
        private string _pendingChoiceA;
        private string[] _pendingResponseA;
        private string _pendingChoiceB;
        private string[] _pendingResponseB;
        private Action<int> _onChoiceSelected;
        private GameObject _choiceContainer;
        private Button _choiceButtonA;
        private Button _choiceButtonB;
        private TMP_Text _choiceTextA;
        private TMP_Text _choiceTextB;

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
            DialogueChoiceInteractable.OnDialogueWithChoicesRequested += OnDialogueWithChoicesRequested;
            MultiStepObjectiveTracker.OnStatusNotification += ShowToast;
            InteractableVfxFeedback.OnStatusMessage += ShowToast;
            MobileInputController.OnInteractRequested += OnMobileAdvanceRequested;
        }

        private void OnDisable()
        {
            DialogueSequenceInteractable.OnDialogueRequested -= OnDialogueRequested;
            DialogueChoiceInteractable.OnDialogueWithChoicesRequested -= OnDialogueWithChoicesRequested;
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
            if (kb == null) return;

            if (_choiceContainer != null && _choiceContainer.activeSelf)
            {
                if (kb.digit1Key.wasPressedThisFrame) SelectChoice(0);
                else if (kb.digit2Key.wasPressedThisFrame) SelectChoice(1);
                return;
            }

            if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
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
            ClearPendingChoices();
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

        private void OnDialogueWithChoicesRequested(
            string speakerName,
            string[] introLines,
            string choiceA,
            string[] responseALines,
            string choiceB,
            string[] responseBLines,
            Action<int> onChoiceSelected,
            Action onFinished)
        {
            ClearPendingChoices();
            _hasPendingChoice = true;
            _pendingChoiceA = choiceA;
            _pendingResponseA = responseALines;
            _pendingChoiceB = choiceB;
            _pendingResponseB = responseBLines;
            _onChoiceSelected = onChoiceSelected;

            string[] startLines = (introLines != null && introLines.Length > 0)
                ? introLines
                : new[] { "How do you respond?" };

            _activeLines = startLines;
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
            if (_choiceContainer != null && _choiceContainer.activeSelf) return;
            AdvanceLine();
        }

        public void AdvanceLine()
        {
            if (!IsDialogueOpen || _activeLines == null) return;
            if (_choiceContainer != null && _choiceContainer.activeSelf) return;

            _lineIndex++;
            if (_lineIndex < _activeLines.Length)
            {
                RefreshDialogueText();
                return;
            }

            if (_hasPendingChoice)
            {
                PresentChoices();
                return;
            }

            CloseDialogue();
        }

        private void RefreshDialogueText()
        {
            if (_choiceContainer != null) _choiceContainer.SetActive(false);
            if (_nextButton != null) _nextButton.gameObject.SetActive(true);

            if (_dialogueBodyText != null && _activeLines != null && _lineIndex < _activeLines.Length)
            {
                _dialogueBodyText.text = _activeLines[_lineIndex];
            }

            if (_nextHintText != null && _activeLines != null)
            {
                bool isLast = _lineIndex >= _activeLines.Length - 1;
                _nextHintText.text = isLast && !_hasPendingChoice
                    ? "Finish  [E / Click]"
                    : "Continue  [E / Click]";
            }
        }

        private void PresentChoices()
        {
            EnsureChoiceUi();
            if (_nextButton != null) _nextButton.gameObject.SetActive(false);
            if (_choiceTextA != null) _choiceTextA.text = "[1]  " + _pendingChoiceA;
            if (_choiceTextB != null) _choiceTextB.text = "[2]  " + _pendingChoiceB;
            if (_choiceContainer != null) _choiceContainer.SetActive(true);
        }

        private void SelectChoice(int index)
        {
            if (!_hasPendingChoice) return;
            _hasPendingChoice = false;
            if (_choiceContainer != null) _choiceContainer.SetActive(false);

            Action<int> choiceCb = _onChoiceSelected;
            string[] responseLines = index == 0 ? _pendingResponseA : _pendingResponseB;
            _pendingChoiceA = null;
            _pendingChoiceB = null;
            _pendingResponseA = null;
            _pendingResponseB = null;
            _onChoiceSelected = null;

            choiceCb?.Invoke(index);

            if (responseLines != null && responseLines.Length > 0)
            {
                _activeLines = responseLines;
                _lineIndex = 0;
                RefreshDialogueText();
                return;
            }

            CloseDialogue();
        }

        private void ClearPendingChoices()
        {
            _hasPendingChoice = false;
            _pendingChoiceA = null;
            _pendingChoiceB = null;
            _pendingResponseA = null;
            _pendingResponseB = null;
            _onChoiceSelected = null;
            if (_choiceContainer != null) _choiceContainer.SetActive(false);
            if (_nextButton != null) _nextButton.gameObject.SetActive(true);
        }

        private void EnsureChoiceUi()
        {
            if (_choiceContainer != null || _dialoguePanel == null) return;

            _choiceContainer = new GameObject("ChoiceButtons", typeof(RectTransform));
            _choiceContainer.transform.SetParent(_dialoguePanel.transform, false);
            RectTransform cr = _choiceContainer.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0f, 0f);
            cr.anchorMax = new Vector2(1f, 0f);
            cr.pivot = new Vector2(0.5f, 0f);
            cr.anchoredPosition = new Vector2(0f, 16f);
            cr.sizeDelta = new Vector2(-48f, 44f);

            _choiceButtonA = CreateChoiceButton("ChoiceA", _choiceContainer.transform, new Vector2(0.0f, 0f), new Vector2(0.49f, 1f), out _choiceTextA);
            _choiceButtonB = CreateChoiceButton("ChoiceB", _choiceContainer.transform, new Vector2(0.51f, 0f), new Vector2(1.0f, 1f), out _choiceTextB);
            _choiceButtonA.onClick.AddListener(() => SelectChoice(0));
            _choiceButtonB.onClick.AddListener(() => SelectChoice(1));
        }

        private static Button CreateChoiceButton(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, out TMP_Text label)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.color = new Color(0.32f, 0.21f, 0.08f, 0.96f);

            Button btn = go.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(0.32f, 0.21f, 0.08f, 0.96f);
            cb.highlightedColor = new Color(0.54f, 0.36f, 0.12f, 1f);
            cb.pressedColor = new Color(0.68f, 0.48f, 0.14f, 1f);
            btn.colors = cb;

            GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            RectTransform tr = txtGo.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(10f, 2f);
            tr.offsetMax = new Vector2(-10f, -2f);

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = 15f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.98f, 0.88f, 0.56f, 1f);
            label = tmp;
            return btn;
        }

        private void CloseDialogue()
        {
            ClearPendingChoices();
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
