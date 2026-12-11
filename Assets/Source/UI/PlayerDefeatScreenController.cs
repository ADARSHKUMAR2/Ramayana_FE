using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Source.Combat;
using Source.Interaction;
using Source.Player;
using Source.Quests;

namespace Source.UI
{
    public class PlayerDefeatScreenController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _defeatPanel;
        [SerializeField] private TMP_Text _headingText;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;
        [SerializeField] private Button _replayButton;
        [SerializeField] private Button _mainMenuButton;

        [Header("Timing & Navigation")]
        [SerializeField] private float _showDelaySeconds = 1.8f;
        [SerializeField] private string _menuSceneName = "Menu";

        private Health _playerHealth;
        private bool _hasTriggered;

        private void Awake()
        {
            ResolveReferences();
            if (_defeatPanel != null) _defeatPanel.SetActive(false);

            if (_replayButton != null)
            {
                _replayButton.onClick.AddListener(OnReplayPressed);
            }

            if (_mainMenuButton != null)
            {
                _mainMenuButton.onClick.AddListener(OnMainMenuPressed);
            }
        }

        private void OnEnable()
        {
            Health.OnDefeated += OnAnyHealthDefeated;
        }

        private void OnDisable()
        {
            Health.OnDefeated -= OnAnyHealthDefeated;
        }

        private void ResolveReferences()
        {
            if (_defeatPanel == null)
            {
                Transform t = transform.Find("SafeArea/ChapterDefeatPanel");
                if (t != null) _defeatPanel = t.gameObject;
            }

            if (_headingText == null && _defeatPanel != null)
            {
                _headingText = _defeatPanel.transform.Find("DefeatHeading")?.GetComponent<TMP_Text>();
            }

            if (_titleText == null && _defeatPanel != null)
            {
                _titleText = _defeatPanel.transform.Find("DefeatTitle")?.GetComponent<TMP_Text>();
            }

            if (_bodyText == null && _defeatPanel != null)
            {
                _bodyText = _defeatPanel.transform.Find("DefeatBody")?.GetComponent<TMP_Text>();
            }

            if (_replayButton == null && _defeatPanel != null)
            {
                _replayButton = _defeatPanel.transform.Find("ReplayButton")?.GetComponent<Button>();
            }

            if (_mainMenuButton == null && _defeatPanel != null)
            {
                _mainMenuButton = _defeatPanel.transform.Find("DefeatMenuButton")?.GetComponent<Button>();
            }

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) _playerHealth = player.GetComponent<Health>();
        }

        private void OnAnyHealthDefeated(Health defeatedHealth)
        {
            if (_hasTriggered || defeatedHealth == null) return;
            if (_playerHealth == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) _playerHealth = player.GetComponent<Health>();
            }

            if (_playerHealth == null || defeatedHealth != _playerHealth) return;

            _hasTriggered = true;
            DisablePlayerControls();
            StartCoroutine(ShowDefeatPanelAfterDelay());
        }

        private void DisablePlayerControls()
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                PlayerController pc = player.GetComponent<PlayerController>();
                PlayerCombat combat = player.GetComponent<PlayerCombat>();
                InteractionController inter = player.GetComponent<InteractionController>();
                if (pc != null) pc.enabled = false;
                if (combat != null) combat.enabled = false;
                if (inter != null) inter.enabled = false;
            }

            CameraController cam = FindAnyObjectByType<CameraController>();
            if (cam != null) cam.enabled = false;
        }

        private IEnumerator ShowDefeatPanelAfterDelay()
        {
            yield return new WaitForSecondsRealtime(_showDelaySeconds);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_headingText != null) _headingText.text = "FALLEN IN BATTLE";
            if (_titleText != null) _titleText.text = "THE TRIAL PAUSES";
            if (_bodyText != null)
            {
                _bodyText.text = "Lord Rama has fallen before the trial was complete. Rise once more and reclaim your path.";
            }

            if (_defeatPanel != null) _defeatPanel.SetActive(true);
        }

        private void OnReplayPressed()
        {
            Time.timeScale = 1f;

            CampaignProgressionManager campaignProgressionManager = FindAnyObjectByType<CampaignProgressionManager>();
            if (campaignProgressionManager != null)
            {
                campaignProgressionManager.PrepareReplayCurrentChapter();
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void OnMainMenuPressed()
        {
            Time.timeScale = 1f;
            if (!string.IsNullOrWhiteSpace(_menuSceneName))
            {
                SceneManager.LoadScene(_menuSceneName);
            }
        }
    }
}
