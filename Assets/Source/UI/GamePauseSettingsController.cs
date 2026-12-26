using Source.Audio;
using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Source.UI
{
    /// <summary>
    /// Persistent royal bronze/gold Settings &amp; Pause overlay mounted automatically across the
    /// Main Menu and every gameplay chapter. Supports clicking the top-right button or pressing
    /// Escape / P, pausing/resuming Time.timeScale cleanly, independent Sound and Music ON/OFF
    /// toggles, a smooth Music Volume slider, Restart Chapter, and Return to Main Menu.
    /// </summary>
    public sealed class GamePauseSettingsController : MonoBehaviour
    {
        private const string MenuSceneName = "Menu";

        public static GamePauseSettingsController Instance { get; private set; }
        public bool IsOpen => _isOpen;

        private Canvas _canvas;
        private RectTransform _safeArea;
        private Button _cornerButton;
        private TMP_Text _cornerLabel;
        private GameObject _modalBackdrop;
        private CanvasGroup _modalGroup;
        private RectTransform _modalCard;
        private TMP_Text _titleText;
        private Button _resumeButton;
        private Button _upgradesButton;
        private TMP_Text _upgradesLabel;
        private CampaignDefinition _upgradesCampaign;
        private Button _soundButton;
        private TMP_Text _soundLabel;
        private Image _soundAccent;
        private Button _musicButton;
        private TMP_Text _musicLabel;
        private Image _musicAccent;
        private Slider _volumeSlider;
        private TMP_Text _volumeValueText;
        private Button _restartButton;
        private Button _menuButton;

        private bool _isOpen;
        private bool _isMenuScene;
        private float _savedTimeScale = 1f;
        private CursorLockMode _savedCursorLock = CursorLockMode.None;
        private bool _savedCursorVisible = true;
        private float _openAnim;
        private Rect _lastSafeArea;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("[GamePauseSettings]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GamePauseSettingsController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            BuildUi();
            EnsureEventSystem();
            SceneManager.activeSceneChanged += OnSceneChanged;
            RefreshSceneMode(SceneManager.GetActiveScene().name);
            RefreshAudioLabels();
            SetModalImmediate(false);
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (_isOpen)
            {
                Time.timeScale = 1f;
                GameAudioManager.Instance?.SetPausedDuck(false);
            }
            if (Instance == this) Instance = null;
        }

        private void OnSceneChanged(Scene prev, Scene next)
        {
            if (_isOpen)
            {
                _isOpen = false;
                Time.timeScale = 1f;
                GameAudioManager.Instance?.SetPausedDuck(false);
            }
            EnsureEventSystem();
            RefreshSceneMode(next.name);
            SetModalImmediate(false);
            RefreshAudioLabels();
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("EventSystem (Auto)");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private void RefreshSceneMode(string sceneName)
        {
            _isMenuScene = string.Equals(sceneName, MenuSceneName, System.StringComparison.OrdinalIgnoreCase)
                           || string.Equals(sceneName, "MainMenu", System.StringComparison.OrdinalIgnoreCase);

            if (_cornerLabel != null)
                _cornerLabel.text = _isMenuScene ? "SETTINGS" : "II  PAUSE";
            if (_cornerButton != null)
            {
                // Avoid colliding with GameHudController's top-right ObjectiveBadge (Ch 1-6)
                bool hasObjectiveBadge = !_isMenuScene && FindAnyObjectByType<GameHudController>() != null;
                var crt = (RectTransform)_cornerButton.transform;
                crt.anchoredPosition = hasObjectiveBadge ? new Vector2(-348f, -36f) : new Vector2(-28f, -24f);
                crt.sizeDelta = new Vector2(hasObjectiveBadge ? 156f : 170f, 52f);
            }
            if (_titleText != null)
                _titleText.text = _isMenuScene ? "SETTINGS" : "PAUSED";
            _upgradesCampaign = null;
            _upgradesButton.gameObject.SetActive(false);
            if (_restartButton != null)
                _restartButton.gameObject.SetActive(!_isMenuScene);
            if (_menuButton != null)
                _menuButton.gameObject.SetActive(!_isMenuScene);
            if (_modalCard != null)
                _modalCard.sizeDelta = new Vector2(540f, _isMenuScene ? 678f : 752f);
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea)
                ApplySafeArea();

            if (JourneyRewards.Visible || JourneyAtlas.Visible) return;
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || (!_isMenuScene && kb.pKey.wasPressedThisFrame)))
            {
                ToggleOpen();
            }

            float target = _isOpen ? 1f : 0f;
            if (Mathf.Abs(_openAnim - target) > 0.001f)
            {
                _openAnim = Mathf.MoveTowards(_openAnim, target, Time.unscaledDeltaTime * 6.5f);
                ApplyModalVisual(_openAnim);
            }
        }

        public void ToggleOpen()
        {
            if (_isOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (_isOpen) return;
            _isOpen = true;
            GameAudioManager.Instance?.PlayUiClick();

            if (!_isMenuScene)
            {
                _savedTimeScale = Time.timeScale > 0f ? Source.Combat.CombatHitVfxController.StableScale : 1f;
                Time.timeScale = 0f;
                _savedCursorLock = Cursor.lockState;
                _savedCursorVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                GameAudioManager.Instance?.SetPausedDuck(true);
            }

            if (_isMenuScene)
            {
                var chapters = FindAnyObjectByType<ChapterSelectController>(FindObjectsInactive.Include);
                _upgradesCampaign = chapters ? chapters.Campaign : null;
                _upgradesButton.gameObject.SetActive(_upgradesCampaign != null);
                RefreshPunya();
            }
            RefreshAudioLabels();
            if (_modalBackdrop != null) _modalBackdrop.SetActive(true);
            if (_resumeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_resumeButton.gameObject);
        }

        private void RefreshPunya()
        {
            if (!_upgradesCampaign) return;
            int balance = Mathf.Max(0, ChapterProgressSave.EarnedPunya(_upgradesCampaign) - Source.Combat.PunyaSkills.Spent);
            _upgradesLabel.text = $"UPGRADES   /   {balance} PUNYA";
        }

        public void Close()
        {
            if (!_isOpen) return;
            _isOpen = false;
            GameAudioManager.Instance?.PlayUiClick();

            if (!_isMenuScene)
            {
                Time.timeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;
                Cursor.lockState = _savedCursorLock;
                Cursor.visible = _savedCursorVisible;
                GameAudioManager.Instance?.SetPausedDuck(false);
            }
        }

        private void SetModalImmediate(bool open)
        {
            _openAnim = open ? 1f : 0f;
            ApplyModalVisual(_openAnim);
        }

        private void ApplyModalVisual(float t)
        {
            float ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 2.5f);
            if (_modalBackdrop != null && _modalBackdrop.activeSelf != (t > 0.001f))
                _modalBackdrop.SetActive(t > 0.001f);
            if (_modalGroup != null)
            {
                _modalGroup.alpha = ease;
                _modalGroup.interactable = _isOpen;
                _modalGroup.blocksRaycasts = _isOpen;
            }
            if (_modalCard != null)
            {
                float s = Mathf.Lerp(0.92f, 1f, ease);
                _modalCard.localScale = new Vector3(s, s, 1f);
            }
        }

        private void OnToggleSound()
        {
            var audio = GameAudioManager.Instance;
            if (audio == null) return;
            audio.ToggleSound();
            if (audio.SoundEnabled) audio.PlayUiClick();
            RefreshAudioLabels();
        }

        private void OnToggleMusic()
        {
            var audio = GameAudioManager.Instance;
            if (audio == null) return;
            audio.ToggleMusic();
            audio.PlayUiClick();
            RefreshAudioLabels();
        }

        private void OnVolumeChanged(float v)
        {
            var audio = GameAudioManager.Instance;
            if (audio != null) audio.SetMusicVolume(v);
            if (_volumeValueText != null) _volumeValueText.text = $"{Mathf.RoundToInt(v * 100f)}%";
        }

        private void OnRestartClicked()
        {
            GameAudioManager.Instance?.PlayUiClick();
            Time.timeScale = 1f;
            _isOpen = false;
            GameAudioManager.Instance?.SetPausedDuck(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void OnMenuClicked()
        {
            GameAudioManager.Instance?.PlayUiClick();
            Time.timeScale = 1f;
            _isOpen = false;
            GameAudioManager.Instance?.SetPausedDuck(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(MenuSceneName);
        }

        private void RefreshAudioLabels()
        {
            var audio = GameAudioManager.Instance;
            bool soundOn = audio == null || audio.SoundEnabled;
            bool musicOn = audio == null || audio.MusicEnabled;
            float vol = audio != null ? audio.MusicVolume : 0.65f;

            if (_soundLabel != null)
                _soundLabel.text = soundOn ? "ALL SOUND   •   ON" : "ALL SOUND   •   OFF";
            if (_soundAccent != null)
                _soundAccent.color = soundOn ? new Color(0.95f, 0.72f, 0.24f, 1f) : new Color(0.45f, 0.30f, 0.28f, 1f);

            if (_musicLabel != null)
                _musicLabel.text = musicOn ? "BACKGROUND MUSIC   •   ON" : "BACKGROUND MUSIC   •   OFF";
            if (_musicAccent != null)
                _musicAccent.color = musicOn ? new Color(0.95f, 0.72f, 0.24f, 1f) : new Color(0.45f, 0.30f, 0.28f, 1f);

            if (_volumeSlider != null && Mathf.Abs(_volumeSlider.value - vol) > 0.005f)
                _volumeSlider.SetValueWithoutNotify(vol);
            if (_volumeValueText != null)
                _volumeValueText.text = $"{Mathf.RoundToInt(vol * 100f)}%";
        }

        private void ApplySafeArea()
        {
            if (_safeArea == null) return;
            _lastSafeArea = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            _safeArea.anchorMin = new Vector2(_lastSafeArea.x / Screen.width, _lastSafeArea.y / Screen.height);
            _safeArea.anchorMax = new Vector2((_lastSafeArea.x + _lastSafeArea.width) / Screen.width,
                                              (_lastSafeArea.y + _lastSafeArea.height) / Screen.height);
            _safeArea.offsetMin = Vector2.zero;
            _safeArea.offsetMax = Vector2.zero;
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("PauseSettingsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 500;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var safeGo = new GameObject("SafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            _safeArea = safeGo.GetComponent<RectTransform>();
            ApplySafeArea();

            // Corner Pause / Settings button (top-right inside safe area)
            _cornerButton = CreateRoyalButton(_safeArea, "CornerPauseButton", "II  PAUSE", new Vector2(170f, 52f), out _cornerLabel, primary: false);
            var crt = (RectTransform)_cornerButton.transform;
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.anchoredPosition = new Vector2(-28f, -24f);
            _cornerLabel.fontSizeMax = 22f;
            _cornerButton.onClick.AddListener(ToggleOpen);

            // Full-screen dim backdrop
            _modalBackdrop = new GameObject("ModalBackdrop", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            _modalBackdrop.transform.SetParent(canvasGo.transform, false);
            var bRt = _modalBackdrop.GetComponent<RectTransform>();
            RoyalFrame.Fit(bRt, 0f, 0f, 1f, 1f);
            _modalBackdrop.GetComponent<Image>().color = new Color(0.05f, 0.03f, 0.04f, 0.72f);
            _modalGroup = _modalBackdrop.GetComponent<CanvasGroup>();

            // Centered Royal Card
            var cardGo = new GameObject("SettingsCard", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(_modalBackdrop.transform, false);
            _modalCard = cardGo.GetComponent<RectTransform>();
            _modalCard.anchorMin = new Vector2(0.5f, 0.5f);
            _modalCard.anchorMax = new Vector2(0.5f, 0.5f);
            _modalCard.pivot = new Vector2(0.5f, 0.5f);
            _modalCard.sizeDelta = new Vector2(540f, 658f);
            RoyalFrame.Mount(cardGo, RoyalFrame.Kind.Panel);

            // Vertical stack inside card
            var stackGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
            stackGo.transform.SetParent(cardGo.transform, false);
            var sRt = stackGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.offsetMin = new Vector2(44f, 38f);
            sRt.offsetMax = new Vector2(-44f, -38f);
            var vlg = stackGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 18f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Title
            _titleText = CreateLabel(stackGo.transform, "Title", "PAUSED", 38f, RoyalFrame.Gold, TextAlignmentOptions.Center, 54f);
            _titleText.characterSpacing = 6f;

            // Subtle gold divider line
            var div = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            div.transform.SetParent(stackGo.transform, false);
            div.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 2f);
            div.GetComponent<Image>().color = new Color(0.95f, 0.72f, 0.28f, 0.55f);

            // Resume (primary golden button)
            _resumeButton = CreateRoyalButton(stackGo.transform, "ResumeBtn", "RESUME", new Vector2(0f, 62f), out _, primary: true);
            _resumeButton.onClick.AddListener(Close);

            _upgradesButton = CreateRoyalButton(stackGo.transform, "Punya", "UPGRADES", new Vector2(0f, 56f), out _upgradesLabel, primary: false);
            _upgradesButton.onClick.AddListener(() =>
            {
                if (_isMenuScene && _upgradesCampaign)
                    JourneyRewards.FromMenu(_upgradesCampaign, _upgradesLabel, _upgradesButton, RefreshPunya);
            });

            // All Sound Toggle
            _soundButton = CreateToggleButton(stackGo.transform, "SoundToggleBtn", "ALL SOUND   •   ON", out _soundLabel, out _soundAccent);
            _soundButton.onClick.AddListener(OnToggleSound);

            // Background Music Toggle
            _musicButton = CreateToggleButton(stackGo.transform, "MusicToggleBtn", "BACKGROUND MUSIC   •   ON", out _musicLabel, out _musicAccent);
            _musicButton.onClick.AddListener(OnToggleMusic);

            // Mobile Haptics Toggle
            var hapticsBtn = CreateToggleButton(stackGo.transform, "HapticsToggleBtn", "", out var hapticsText, out var hapticsAccent);
            void RefreshHaptics()
            {
                bool on = GameHaptics.Enabled;
                hapticsText.text = on ? "HAPTICS   •   ON" : "HAPTICS   •   OFF";
                hapticsAccent.color = on ? RoyalFrame.Gold : Color.gray;
            }
            hapticsBtn.onClick.AddListener(() =>
            {
                GameHaptics.Toggle();
                if (GameHaptics.Enabled) GameHaptics.Medium();
                RefreshHaptics();
            });
            RefreshHaptics();

            var impact = CreateToggleButton(stackGo.transform, "CombatMotion", "", out var impactText, out var accent);
            void RefreshImpact()
            {
                bool reduced = Source.Combat.CombatHitVfxController.ReducedImpacts;
                impactText.text = reduced ? "IMPACTS   •   REDUCED" : "IMPACTS   •   FULL";
                accent.color = reduced ? Color.gray : RoyalFrame.Gold;
            }
            impact.onClick.AddListener(() =>
            {
                Source.Combat.CombatHitVfxController.ReducedImpacts = !Source.Combat.CombatHitVfxController.ReducedImpacts;
                RefreshImpact();
            });
            RefreshImpact();

            // Volume Slider Row
            BuildVolumeRow(stackGo.transform);

            // Gameplay-only action buttons
            _restartButton = CreateRoyalButton(stackGo.transform, "RestartBtn", "RESTART CHAPTER", new Vector2(0f, 56f), out _, primary: false);
            _restartButton.onClick.AddListener(OnRestartClicked);

            _menuButton = CreateRoyalButton(stackGo.transform, "MenuBtn", "MAIN MENU", new Vector2(0f, 56f), out _, primary: false);
            _menuButton.onClick.AddListener(OnMenuClicked);
        }

        private void BuildVolumeRow(Transform parent)
        {
            var row = new GameObject("VolumeRow", typeof(RectTransform), typeof(VerticalLayoutGroup));
            row.transform.SetParent(parent, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 70f);
            var rv = row.GetComponent<VerticalLayoutGroup>();
            rv.spacing = 8f;
            rv.childControlWidth = true;
            rv.childControlHeight = false;
            rv.childForceExpandWidth = true;

            // Header line ("MUSIC VOLUME" + "65%")
            var head = new GameObject("VolHeader", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            head.transform.SetParent(row.transform, false);
            head.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 26f);
            var hl = head.GetComponent<HorizontalLayoutGroup>();
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = true;

            CreateLabel(head.transform, "VolLabel", "MUSIC VOLUME", 19f, RoyalFrame.Ivory, TextAlignmentOptions.Left, 26f);
            _volumeValueText = CreateLabel(head.transform, "VolValue", "65%", 19f, RoyalFrame.Gold, TextAlignmentOptions.Right, 26f);

            // Slider
            var sGo = new GameObject("MusicSlider", typeof(RectTransform), typeof(Slider));
            sGo.transform.SetParent(row.transform, false);
            var sRt = sGo.GetComponent<RectTransform>();
            sRt.sizeDelta = new Vector2(0f, 30f);

            var bg = new GameObject("TrackBg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(sGo.transform, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.34f);
            bgRt.anchorMax = new Vector2(1f, 0.66f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.16f, 0.10f, 0.10f, 0.96f);

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sGo.transform, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.34f);
            faRt.anchorMax = new Vector2(1f, 0.66f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var fRt = fill.GetComponent<RectTransform>();
            RoyalFrame.Fit(fRt, 0f, 0f, 1f, 1f);
            fill.GetComponent<Image>().color = new Color(0.95f, 0.72f, 0.24f, 1f);

            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(sGo.transform, false);
            RoyalFrame.Fit(handleArea.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            var hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(26f, 26f);
            handle.GetComponent<Image>().color = RoyalFrame.Gold;

            _volumeSlider = sGo.GetComponent<Slider>();
            _volumeSlider.minValue = 0f;
            _volumeSlider.maxValue = 1f;
            _volumeSlider.value = GameAudioManager.Instance != null ? GameAudioManager.Instance.MusicVolume : 0.65f;
            _volumeSlider.fillRect = fRt;
            _volumeSlider.handleRect = hRt;
            _volumeSlider.targetGraphic = handle.GetComponent<Image>();
            _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        private Button CreateToggleButton(Transform parent, string name, string text, out TMP_Text label, out Image accentBar)
        {
            var btn = CreateRoyalButton(parent, name, text, new Vector2(0f, 56f), out label, primary: false);
            var barGo = new GameObject("StatusAccent", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(btn.transform, false);
            var rt = barGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.18f);
            rt.anchorMax = new Vector2(0f, 0.82f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(14f, 0f);
            rt.sizeDelta = new Vector2(8f, 0f);
            accentBar = barGo.GetComponent<Image>();
            accentBar.raycastTarget = false;
            return btn;
        }

        private Button CreateRoyalButton(Transform parent, string name, string text, Vector2 size, out TMP_Text label, bool primary)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = primary ? new Color(0.84f, 0.60f, 0.18f, 1f) : Color.clear;
            if (!primary) RoyalFrame.Mount(go, RoyalFrame.Kind.Key);

            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.04f, 0.94f, 1f);
            colors.pressedColor = new Color(0.86f, 0.80f, 0.70f, 1f);
            colors.selectedColor = new Color(1.12f, 1.06f, 0.92f, 1f);
            btn.colors = colors;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(go.transform, false);
            RoyalFrame.Fit(lblGo.GetComponent<RectTransform>(), 0.04f, 0.08f, 0.96f, 0.92f);
            label = lblGo.GetComponent<TMP_Text>();
            label.text = text;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            RoyalFrame.Type(label, primary ? new Color(0.14f, 0.07f, 0.05f, 1f) : RoyalFrame.Ivory, 24f);
            if (primary) label.fontStyle = FontStyles.Bold;

            return btn;
        }

        private static TMP_Text CreateLabel(Transform parent, string name, string text, float maxSize, Color color, TextAlignmentOptions align, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
            var t = go.GetComponent<TMP_Text>();
            t.text = text;
            t.alignment = align;
            t.raycastTarget = false;
            RoyalFrame.Type(t, color, maxSize);
            return t;
        }
    }
}
