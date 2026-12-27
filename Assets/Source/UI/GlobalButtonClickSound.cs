using System.Collections.Generic;
using Source.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Source.UI
{
    /// <summary>
    /// Automatically attaches the Settings button click sound (GameAudioManager.PlayUiClick)
    /// to every UnityEngine.UI.Button across all scenes, prefabs, and dynamically-created popups.
    /// Combined with the 60ms throttle inside GameAudioManager.PlayUiClick, buttons that already
    /// call PlayUiClick manually will never double-fire.
    /// </summary>
    public sealed class GlobalButtonClickSound : MonoBehaviour
    {
        private const float ScanIntervalSeconds = 0.45f;

        private static GlobalButtonClickSound _instance;
        private readonly HashSet<Button> _boundButtons = new();
        private float _nextScanTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("[GlobalButtonClickSound]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<GlobalButtonClickSound>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            BindAllActiveButtons();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_instance == this) _instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Clear destroyed references on scene transitions
            _boundButtons.RemoveWhere(b => b == null);
            BindAllActiveButtons();
            _nextScanTime = Time.unscaledTime + ScanIntervalSeconds;
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextScanTime) return;
            _nextScanTime = Time.unscaledTime + ScanIntervalSeconds;
            BindAllActiveButtons();
        }

        private void BindAllActiveButtons()
        {
            var buttons = FindObjectsByType<Button>();
            for (int i = 0; i < buttons.Length; i++)
            {
                var btn = buttons[i];
                if (btn == null || _boundButtons.Contains(btn)) continue;
                _boundButtons.Add(btn);
                btn.onClick.AddListener(OnAnyButtonClicked);
            }
        }

        private static void OnAnyButtonClicked()
        {
            GameAudioManager.Instance?.PlayUiClick();
        }
    }
}
