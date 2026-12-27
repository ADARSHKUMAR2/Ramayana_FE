using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Source.Audio
{
    public enum MusicMood
    {
        Menu = 0,
        Exploration = 1,
        Battle = 2,
        Boss = 3,
        BossClimax = 4
    }

    public enum CombatSfx
    {
        Shankha,
        VictoryGong,
        TempleBell,
        ThunderSlam,
        GadaHit,
        SwordSlash,
        ParryClang,
        BowShot,
        WindDash,
        QuakeSlam,
        EnemyHit,
        EnemyDefeat,
        HeroHit,
        TidalCrash,
        Cyclone,
        EagleCry,
        FireBurst,
        DivineImpact,
        AstraLaunch,
        ShadowCharge,
        ShadowBolt,
        HitSpark
    }

    /// <summary>
    /// Persistent audio manager for all chapters (I–XV):
    /// - 5 studio-recorded loudness-matched music tracks (Menu, Exploration, Battle, Boss, BossClimax)
    ///   with smooth unscaled crossfades, squared-curve volume scaling, pause/dialogue/stinger ducking.
    /// - Complete Battle SFX pack + real acoustic Conch Shell (Shankha), Bronze Gong, Temple Bell,
    ///   and rolling Thunder recordings with pitch variation to prevent repetitive fatigue.
    /// </summary>
    public sealed class GameAudioManager : MonoBehaviour
    {
        private const string PrefSoundEnabled = "ayodhya_sound_enabled";
        private const string PrefMusicEnabled = "ayodhya_music_enabled";
        private const string PrefMusicVolume = "ayodhya_music_volume";

        private const string UiClickPath = "Audio/UI_Click";
        private const float CrossfadeSeconds = 2.2f;

        private static readonly string[] TrackPaths =
        {
            "Audio/BGM_MainMenu",
            "Audio/BGM_Gameplay",
            "Audio/BGM_Battle",
            "Audio/BGM_Boss",
            "Audio/BGM_BossClimax"
        };

        private static readonly string[] SfxNames =
        {
            "SFX_Shankha",
            "SFX_VictoryGong",
            "SFX_TempleBell",
            "SFX_ThunderSlam",
            "SFX_GadaHit",
            "SFX_SwordSlash",
            "SFX_ParryClang",
            "SFX_BowShot",
            "SFX_WindDash",
            "SFX_QuakeSlam",
            "SFX_EnemyHit",
            "SFX_EnemyDefeat",
            "SFX_HeroHit",
            "SFX_TidalCrash",
            "SFX_Cyclone",
            "SFX_EagleCry",
            "SFX_FireBurst",
            "SFX_DivineImpact",
            "SFX_AstraLaunch",
            "SFX_ShadowCharge",
            "SFX_ShadowBolt",
            "SFX_HitSpark"
        };

        public static GameAudioManager Instance { get; private set; }

        public bool SoundEnabled { get; private set; } = true;
        public bool MusicEnabled { get; private set; } = true;
        public float MusicVolume { get; private set; } = 0.65f;
        public MusicMood CurrentMood => _targetMood;

        private readonly AudioSource[] _musicSources = new AudioSource[5];
        private readonly float[] _weights = new float[5];
        private readonly Dictionary<CombatSfx, AudioClip> _sfxClips = new();
        private AudioSource _sfxSource;
        private AudioSource _stingerSource;
        private AudioSource _uiSource;
        private AudioClip _uiClickClip;

        private MusicMood _targetMood = MusicMood.Menu;
        private readonly float[] _fadeFrom = new float[TrackPaths.Length];
        private readonly float[] _nextCue = new float[SfxNames.Length];
        private float _fade = 1f;
        private float _combatUntil;
        private float _currentDuck = 1f;
        private float _stingerDuckUntil;
        private float _lastUiClickTime = -10f;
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

            for (int i = 0; i < TrackPaths.Length; i++)
                _musicSources[i] = CreateLoopSource($"BGM_{(MusicMood)i}", Resources.Load<AudioClip>(TrackPaths[i]));

            _uiSource = CreateOneShotSource("SFX_UI", true);
            _sfxSource = CreateOneShotSource("SFX_Combat", false);
            _stingerSource = CreateOneShotSource("SFX_Stinger", true);
            _uiClickClip = Resources.Load<AudioClip>(UiClickPath);

            for (int i = 0; i < SfxNames.Length; i++)
            {
                var clip = Resources.Load<AudioClip>("Audio/SFX/" + SfxNames[i]);
                if (clip != null) _sfxClips[(CombatSfx)i] = clip;
            }

            ApplyMasterSoundState();
            SceneManager.activeSceneChanged += OnSceneChanged;

            string activeName = SceneManager.GetActiveScene().name;
            _targetMood = DefaultMoodForScene(activeName);
            for (int i = 0; i < _weights.Length; i++)
                _weights[i] = (i == (int)_targetMood) ? 1f : 0f;
            EnsureSourcePlaying((int)_targetMood);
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

        private AudioSource CreateOneShotSource(string label, bool ignorePause)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            src.priority = 96;
            src.ignoreListenerPause = ignorePause;
            return src;
        }

        private void EnsureSourcePlaying(int index)
        {
            if (index < 0 || index >= _musicSources.Length) return;
            var src = _musicSources[index];
            if (src == null || src.clip == null || src.isPlaying) return;
            src.UnPause();
            if (!src.isPlaying) src.Play();
        }

        private static bool IsMenuScene(string sceneName)
        {
            return string.Equals(sceneName, "Menu", System.StringComparison.OrdinalIgnoreCase)
                   || string.Equals(sceneName, "MainMenu", System.StringComparison.OrdinalIgnoreCase);
        }

        public static MusicMood DefaultMoodForScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || IsMenuScene(sceneName)) return MusicMood.Menu;
            return MusicMood.Exploration;
        }

        private void OnSceneChanged(Scene prev, Scene next)
        {
            _pauseDuck = false;
            _dialogueDuck = false;
            var mood = DefaultMoodForScene(next.name);
            SetMood(mood);

            // Play a soft distant conch shell (Shankha) when entering battle/boss chapters!
            if (next.name.Contains("Chapter12"))
                PlayShankha(0.68f);
        }

        public void SetMood(MusicMood mood, bool restart = false)
        {
            // Explicit chapter cues always take precedence over enemy proximity.
            _combatUntil = 0f;
            if (_targetMood != mood)
            {
                System.Array.Copy(_weights, _fadeFrom, _weights.Length);
                _fade = 0f;
                _targetMood = mood;
            }
            int idx = (int)mood;
            if (restart && idx >= 0 && idx < _musicSources.Length && _musicSources[idx] != null && _musicSources[idx].clip != null)
                _musicSources[idx].time = 0f;
            EnsureSourcePlaying(idx);
        }

        // Multiple enemies can refresh the same encounter. A pause or stagger
        // should not end it, and an enemy despawn needs no cleanup callback.
        public void ReportCombat()
        {
            if (Time.timeScale <= 0f) return;
            if (_targetMood == MusicMood.Exploration) SetMood(MusicMood.Battle);
            else if (_combatUntil == 0f) return;
            _combatUntil = Time.time + 2.5f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            if (_combatUntil > 0f && Time.time >= _combatUntil)
                SetMood(MusicMood.Exploration);

            int targetIdx = (int)_targetMood;
            _fade = Mathf.Min(1f, _fade + dt / CrossfadeSeconds);
            float blend = Mathf.SmoothStep(0f, 1f, _fade);
            for (int i = 0; i < _weights.Length; i++)
            {
                float goal = (i == targetIdx) ? 1f : 0f;
                _weights[i] = Mathf.Lerp(_fadeFrom[i], goal, blend);
                // Pause completely faded-out streams to save CPU/battery on mobile
                if (i != targetIdx && _fade >= 1f && _musicSources[i] != null && _musicSources[i].isPlaying)
                    _musicSources[i].Pause();
            }

            float targetDuck = 1f;
            if (_pauseDuck) targetDuck *= 0.45f;
            if (_dialogueDuck) targetDuck *= 0.42f;
            if (Time.unscaledTime < _stingerDuckUntil) targetDuck *= 0.56f;
            _currentDuck = Mathf.MoveTowards(_currentDuck, targetDuck, 3.0f * dt);

            ApplyMusicGains();
        }

        private void ApplyMasterSoundState()
        {
            AudioListener.volume = SoundEnabled ? 1f : 0f;
        }

        private void ApplyMusicGains()
        {
            float sliderGain = MusicVolume * MusicVolume;
            float active = (SoundEnabled && MusicEnabled && MusicVolume > 0.001f) ? 1f : 0f;
            float total = sliderGain * active * _currentDuck;

            for (int i = 0; i < _musicSources.Length; i++)
            {
                if (_musicSources[i] != null)
                    _musicSources[i].volume = _weights[i] * total;
            }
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
            // Throttle prevents double-firing when both manual callers and GlobalButtonClickSound trigger.
            float now = Time.unscaledTime;
            if (now - _lastUiClickTime < 0.06f) return;
            _lastUiClickTime = now;

            GameHaptics.Light();
            if (!SoundEnabled || _uiSource == null || _uiClickClip == null) return;
            _uiSource.pitch = Random.Range(0.96f, 1.04f);
            _uiSource.PlayOneShot(_uiClickClip, 0.55f);
        }

        // Limit simultaneous copies when area attacks hit a whole group.
        public void PlayEffect(CombatSfx cue, float volume)
        {
            int index = (int)cue;
            if (!SoundEnabled || Time.unscaledTime < _nextCue[index]) return;
            _nextCue[index] = Time.unscaledTime + (cue == CombatSfx.HitSpark ? .09f : .18f);
            PlaySfx(cue, volume, .045f);
        }

        public void PlaySfx(CombatSfx sfx, float volume = 0.8f, float pitchSpread = 0.06f)
        {
            TriggerHapticForSfx(sfx);
            if (!SoundEnabled || !_sfxClips.TryGetValue(sfx, out var clip) || clip == null) return;
            bool isStinger = sfx == CombatSfx.Shankha || sfx == CombatSfx.VictoryGong;
            var src = isStinger ? _stingerSource : _sfxSource;
            if (src == null) return;
            src.pitch = isStinger ? 1f : Random.Range(1f - pitchSpread, 1f + pitchSpread);
            src.PlayOneShot(clip, Mathf.Clamp01(volume));
            if (isStinger)
                _stingerDuckUntil = Mathf.Max(_stingerDuckUntil, Time.unscaledTime + (sfx == CombatSfx.Shankha ? 2.4f : 2.1f));
        }

        private static void TriggerHapticForSfx(CombatSfx sfx)
        {
            switch (sfx)
            {
                case CombatSfx.BowShot:
                case CombatSfx.SwordSlash:
                    GameHaptics.Light();
                    break;
                case CombatSfx.GadaHit:
                case CombatSfx.WindDash:
                case CombatSfx.EnemyHit:
                    GameHaptics.Medium();
                    break;
                case CombatSfx.QuakeSlam:
                case CombatSfx.ThunderSlam:
                    GameHaptics.Heavy();
                    break;
                case CombatSfx.ParryClang:
                    GameHaptics.Parry();
                    break;
                case CombatSfx.EnemyDefeat:
                    GameHaptics.Defeat();
                    break;
                case CombatSfx.HeroHit:
                    GameHaptics.HeroHit();
                    break;
                case CombatSfx.VictoryGong:
                    GameHaptics.Victory();
                    break;
                case CombatSfx.Shankha:
                    GameHaptics.Medium();
                    break;
            }
        }

        public void PlayShankha(float vol = 0.78f) => PlaySfx(CombatSfx.Shankha, vol, 0f);
        public void PlayVictoryGong(float vol = 0.78f) => PlaySfx(CombatSfx.VictoryGong, vol, 0f);
        public void PlayTempleBell(float vol = 0.62f) => PlaySfx(CombatSfx.TempleBell, vol, 0.03f);
        public void PlayThunderSlam(float vol = 0.78f) => PlaySfx(CombatSfx.ThunderSlam, vol, 0.05f);
        public void PlayGadaHit(float vol = 0.84f) => PlaySfx(CombatSfx.GadaHit, vol, 0.08f);
        public void PlaySwordSlash(float vol = 0.72f) => PlaySfx(CombatSfx.SwordSlash, vol, 0.08f);
        public void PlayParryClang(float vol = 0.86f) => PlaySfx(CombatSfx.ParryClang, vol, 0.06f);
        public void PlayBowShot(float vol = 0.76f) => PlaySfx(CombatSfx.BowShot, vol, 0.07f);
        public void PlayWindDash(float vol = 0.72f) => PlaySfx(CombatSfx.WindDash, vol, 0.06f);
        public void PlayQuakeSlam(float vol = 0.88f) => PlaySfx(CombatSfx.QuakeSlam, vol, 0.05f);
        public void PlayEnemyHit(float vol = 0.68f) => PlaySfx(CombatSfx.EnemyHit, vol, 0.09f);
        public void PlayEnemyDefeat(float vol = 0.82f) => PlaySfx(CombatSfx.EnemyDefeat, vol, 0.06f);
        public void PlayHeroHit(float vol = 0.75f) => PlaySfx(CombatSfx.HeroHit, vol, 0.06f);
    }
}
