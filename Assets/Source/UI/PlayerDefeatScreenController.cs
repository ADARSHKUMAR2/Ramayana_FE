using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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

        [Header("Watch Ad to Revive")]
        [SerializeField, Min(0)] private int _maxRevivesPerChapter = 2;
        [SerializeField] private float _reviveInvulnerableSeconds = 3.0f;

        private Health _playerHealth;
        private Button _reviveButton;
        private TMP_Text _reviveButtonLabel;
        private int _revivesUsed;
        private bool _hasTriggered;
        private bool _isShowingAd;
        private float _nextAdPollTime;
        private string _adStatusNote;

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

            RewardedAdManager.EnsureInstance();
            EnsureReviveButton();
        }

        private void EnsureReviveButton()
        {
            if (_defeatPanel == null || _reviveButton != null) return;

            Transform existing = _defeatPanel.transform.Find("WatchAdReviveButton");
            if (existing != null)
            {
                _reviveButton = existing.GetComponent<Button>();
                _reviveButtonLabel = existing.GetComponentInChildren<TMP_Text>(true);
                if (_reviveButton != null) _reviveButton.onClick.AddListener(OnWatchAdRevivePressed);
                return;
            }

            var go = new GameObject("WatchAdReviveButton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_defeatPanel.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 118f);
            rt.sizeDelta = new Vector2(440f, 66f);

            var img = go.GetComponent<Image>();
            img.color = new Color(0.56f, 0.24f, 0.08f, 0.96f);
            RoyalFrame.Mount(go, RoyalFrame.Kind.Key);

            _reviveButton = go.GetComponent<Button>();
            _reviveButton.targetGraphic = img;
            _reviveButton.onClick.AddListener(OnWatchAdRevivePressed);
            var juice = go.AddComponent<MenuUiButtonJuice>();
            juice.Configure(isPrimaryCta: true, hoverScale: 1.07f);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(go.transform, false);
            RoyalFrame.Fit(lblGo.GetComponent<RectTransform>(), 0.06f, 0.08f, 0.94f, 0.92f);
            _reviveButtonLabel = lblGo.GetComponent<TextMeshProUGUI>();
            if (_headingText != null) _reviveButtonLabel.font = _headingText.font;
            _reviveButtonLabel.color = RoyalFrame.Ivory;
            _reviveButtonLabel.fontStyle = FontStyles.Bold;
            _reviveButtonLabel.alignment = TextAlignmentOptions.Center;
            _reviveButtonLabel.enableAutoSizing = true;
            _reviveButtonLabel.fontSizeMin = 14f;
            _reviveButtonLabel.fontSizeMax = 24f;
            _reviveButtonLabel.raycastTarget = false;
            RefreshReviveButton();
        }

        private void Update()
        {
            if (_defeatPanel != null && _defeatPanel.activeInHierarchy && !_isShowingAd && Time.unscaledTime >= _nextAdPollTime)
            {
                _nextAdPollTime = Time.unscaledTime + 0.5f;
                RefreshReviveButton();
            }
        }

        private void RefreshReviveButton()
        {
            if (_reviveButton == null) return;
            int remaining = Mathf.Max(0, _maxRevivesPerChapter - _revivesUsed);
            bool ready = RewardedAdManager.IsAdAvailable;
            bool loading = !ready && RewardedAdManager.IsAdLoading;
            _reviveButton.gameObject.SetActive(remaining > 0);
            // Keep button clickable while revives remain so tapping never triggers locked shake feedback;
            // instead, tapping when not ready actively triggers a fresh AdMob load retry.
            _reviveButton.interactable = remaining > 0 && !_isShowingAd;
            if (_reviveButtonLabel != null)
            {
                if (ready) _reviveButtonLabel.text = $"WATCH AD  •  REVIVE  ({remaining} LEFT)";
                else if (loading) _reviveButtonLabel.text = "LOADING AD…  (TAP TO RETRY)";
                else _reviveButtonLabel.text = "NO AD READY  •  TAP TO RETRY";
            }
            if (_bodyText != null && remaining > 0)
            {
                if (ready)
                {
                    _adStatusNote = null;
                    _bodyText.text = "Lord Rama has fallen before the trial was complete. Watch a short ad to revive right here with full health, or replay the chapter.";
                }
                else if (!string.IsNullOrEmpty(_adStatusNote))
                {
                    _bodyText.text = _adStatusNote;
                }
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
                int remaining = Mathf.Max(0, _maxRevivesPerChapter - _revivesUsed);
                _bodyText.text = remaining > 0
                    ? "Lord Rama has fallen before the trial was complete. Watch a short ad to revive right here with full health, or replay the chapter."
                    : "Lord Rama has fallen before the trial was complete. Rise once more and reclaim your path.";
            }

            EnsureReviveButton();
            RefreshReviveButton();
            if (_defeatPanel != null) _defeatPanel.SetActive(true);
        }

        private void OnWatchAdRevivePressed()
        {
            if (_isShowingAd || _revivesUsed >= _maxRevivesPerChapter) return;
            RewardedAdManager.EnsureInstance();

            if (!RewardedAdManager.IsAdAvailable)
            {
                RewardedAdManager.Instance.PrepareAd(forceRetry: true);
                string err = RewardedAdManager.LastError;
                _adStatusNote = string.IsNullOrEmpty(err)
                    ? "Loading a revive ad… please wait a moment and tap again, or replay the chapter."
                    : "No revive ad is available right now. Retrying — tap again shortly, or replay the chapter.";
                RefreshReviveButton();
                return;
            }

            _isShowingAd = true;
            _adStatusNote = null;
            RefreshReviveButton();

            RewardedAdManager.Instance.ShowRewardedReviveAd(
                onRewardEarned: () =>
                {
                    _isShowingAd = false;
                    _adStatusNote = null;
                    _revivesUsed++;
                    RevivePlayerInPlace();
                },
                onClosedWithoutReward: () =>
                {
                    _isShowingAd = false;
                    _adStatusNote = "Ad closed before completing. Tap again to retry, or replay the chapter.";
                    RefreshReviveButton();
                });
        }

        private void RevivePlayerInPlace()
        {
            Time.timeScale = 1f;
            if (_defeatPanel != null) _defeatPanel.SetActive(false);
            _hasTriggered = false;

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                if (_playerHealth == null) _playerHealth = player.GetComponent<Health>();
                if (_playerHealth != null)
                {
                    _playerHealth.RestoreFullHealth();
                    StartCoroutine(TemporaryReviveShieldRoutine(_playerHealth, _reviveInvulnerableSeconds));
                }

                // Reset Rama's Animator & RamaAnimationDriver cleanly out of the Defeat pose
                RamaAnimationDriver animDriver = player.GetComponent<RamaAnimationDriver>();
                if (animDriver != null)
                {
                    animDriver.Revive();
                }
                else
                {
                    Animator fallbackAnim = player.GetComponent<Animator>();
                    if (fallbackAnim != null)
                    {
                        fallbackAnim.ResetTrigger("Defeat");
                        fallbackAnim.Rebind();
                        fallbackAnim.Update(0f);
                    }
                }

                // Golden divine revival burst
                try
                {
                    DivineCombatVfxRuntime.Instance.SpawnShockwaveDome(player.transform.position, new Color(1f, 0.84f, 0.28f, 1f), 4.2f);
                    DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(player.transform.position, new Color(1f, 0.84f, 0.28f, 1f), 4.5f, 1.1f);
                }
                catch { }

                PlayerController pc = player.GetComponent<PlayerController>();
                PlayerCombat combat = player.GetComponent<PlayerCombat>();
                InteractionController inter = player.GetComponent<InteractionController>();
                if (pc != null) pc.enabled = true;
                if (combat != null) combat.enabled = true;
                if (inter != null) inter.enabled = true;
            }

            CameraController cam = FindAnyObjectByType<CameraController>();
            if (cam != null) cam.enabled = true;

            if (Touchscreen.current == null)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private static IEnumerator TemporaryReviveShieldRoutine(Health health, float seconds)
        {
            if (health == null) yield break;
            health.IsInvulnerable = true;
            yield return new WaitForSeconds(seconds);
            if (health != null && !health.IsDefeated)
            {
                health.IsInvulnerable = false;
            }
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
