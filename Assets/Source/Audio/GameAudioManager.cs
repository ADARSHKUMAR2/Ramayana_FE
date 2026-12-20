using UnityEngine;
using UnityEngine.SceneManagement;

namespace Source.Audio
{
    /// <summary>
    /// Persistent audio manager providing separate soothing looping soundtracks for
    /// the Main Menu (BGM_MainMenu) and gameplay chapters (BGM_Gameplay) with smooth
    /// unscaled crossfades, squared-curve volume scaling, pause/dialogue ducking,
    /// PlayerPrefs persistence, and independent Sound / Music ON-OFF toggles.
    /// </summary>
    public sealed class GameAudioManager : MonoBehaviour
    {
        private const string PrefSoundEnabled = "ayodhya_sound_enabled";
        private const string PrefMusicEnabled = "ayodhya_music_enabled";
        private const string PrefMusicVolume = "ayodhya_music_volume";

        private const string MenuTrackPath = "Audio/BGM_MainMenu";
        private const string GameplayTrackPath = "Audio/BGM_Gameplay";
        private const string UiClickPath = "Audio/UI_Click";

        private const float CrossfadeSpeed = 1.15f; // ~0.9s smooth blend

        public static GameAudioManager Instance { get; private set; }

        public bool SoundEnabled { get; private set; } = true;
        public bool MusicEnabled { get; private set; } = true;
        public float MusicVolume { get; private set; } = 0.65f;

        private AudioSource _menuSource;
        private AudioSource _gameplaySource;
        private AudioSource _uiSource;
        private AudioClip _uiClickClip;

        private float _menuWeight;
        private float _gameplayWeight;
        private float _currentDuck = 1f;
        private bool _targetIsMenu;
        private bool _pauseDuck;
        private bool _dialogueDuck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("[GameAudioManager]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameAudioManager>();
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

            SoundEnabled = PlayerPrefs.GetInt(PrefSoundEnabled, 1) == 1;
            MusicEnabled = PlayerPrefs.GetInt(PrefMusicEnabled, 1) == 1;
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVolume, 0.65f));

            _menuSource = CreateLoopSource("BGM_Menu", Resources.Load<AudioClip>(MenuTrackPath));
            _gameplaySource = CreateLoopSource("BGM_Gameplay", Resources.Load<AudioClip>(GameplayTrackPath));

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.loop = false;
            _uiSource.spatialBlend = 0f;
            _uiSource.ignoreListenerPause = true;
            _uiClickClip = Resources.Load<AudioClip>(UiClickPath);

            ApplyMasterSoundState();
            SceneManager.activeSceneChanged += OnSceneChanged;

            string activeName = SceneManager.GetActiveScene().name;
            _targetIsMenu = IsMenuScene(activeName);
            _menuWeight = _targetIsMenu ? 1f : 0f;
            _gameplayWeight = _targetIsMenu ? 0f : 1f;
            StartActiveTracks();
            ApplyMusicGains();
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (Instance == this) Instance = null;
        }

        private AudioSource CreateLoopSource(string label, AudioClip clip)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var src = child.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.priority = 64;
            src.volume = 0f;
            src.ignoreListenerPause = true;
            return src;
        }

        private void StartActiveTracks()
        {
            if (_menuSource != null && _menuSource.clip != null && !_menuSource.isPlaying)
                _menuSource.Play();
            if (_gameplaySource != null && _gameplaySource.clip != null && !_gameplaySource.isPlaying)
                _gameplaySource.Play();
        }

        private static bool IsMenuScene(string sceneName)
        {
            return string.Equals(sceneName, "Menu", System.StringComparison.OrdinalIgnoreCase)
                   || string.Equals(sceneName, "MainMenu", System.StringComparison.OrdinalIgnoreCase);
        }

        private void OnSceneChanged(Scene prev, Scene next)
        {
            _targetIsMenu = IsMenuScene(next.name);
            _pauseDuck = false;
            _dialogueDuck = false;
            StartActiveTracks();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            float desiredMenu = _targetIsMenu ? 1f : 0f;
            float desiredGame = _targetIsMenu ? 0f : 1f;
            _menuWeight = Mathf.MoveTowards(_menuWeight, desiredMenu, CrossfadeSpeed * dt);
            _gameplayWeight = Mathf.MoveTowards(_gameplayWeight, desiredGame, CrossfadeSpeed * dt);

            float targetDuck = 1f;
            if (_pauseDuck) targetDuck *= 0.48f;
            if (_dialogueDuck) targetDuck *= 0.42f;
            _currentDuck = Mathf.MoveTowards(_currentDuck, targetDuck, 2.8f * dt);

            ApplyMusicGains();
        }

        private void ApplyMasterSoundState()
        {
            AudioListener.volume = SoundEnabled ? 1f : 0f;
        }

        private void ApplyMusicGains()
        {
            // Squared curve gives natural perceived loudness over full slider travel (true silence at 0).
            float sliderGain = MusicVolume * MusicVolume;
            float active = (SoundEnabled && MusicEnabled && MusicVolume > 0.001f) ? 1f : 0f;
            float total = sliderGain * active * _currentDuck;

            if (_menuSource != null) _menuSource.volume = _menuWeight * total;
            if (_gameplaySource != null) _gameplaySource.volume = _gameplayWeight * total;
        }

        public void SetSoundEnabled(bool enabled)
        {
            SoundEnabled = enabled;
            PlayerPrefs.SetInt(PrefSoundEnabled, enabled ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMasterSoundState();
            ApplyMusicGains();
        }

        public void ToggleSound() => SetSoundEnabled(!SoundEnabled);

        public void SetMusicEnabled(bool enabled)
        {
            MusicEnabled = enabled;
            PlayerPrefs.SetInt(PrefMusicEnabled, enabled ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMusicGains();
        }

        public void ToggleMusic() => SetMusicEnabled(!MusicEnabled);

        public void SetMusicVolume(float normalized01)
        {
            MusicVolume = Mathf.Clamp01(normalized01);
            PlayerPrefs.SetFloat(PrefMusicVolume, MusicVolume);
            PlayerPrefs.Save();
            ApplyMusicGains();
        }

        public void SetPausedDuck(bool paused) => _pauseDuck = paused;

        public void SetDialogueDuck(bool active) => _dialogueDuck = active;

        public void PlayUiClick()
        {
            if (!SoundEnabled || _uiSource == null || _uiClickClip == null) return;
            _uiSource.pitch = Random.Range(0.96f, 1.04f);
            _uiSource.PlayOneShot(_uiClickClip, 0.55f);
        }
    }
}
