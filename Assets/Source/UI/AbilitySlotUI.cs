using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Source.UI
{
    public sealed class AbilitySlotUI : MonoBehaviour
    {
        private enum State { Initial, Unavailable, Ready, Active, Cooling }

        [Header("Artwork")]
        [SerializeField] private RectTransform _medallion;
        [SerializeField] private Image _icon, _progress, _glow, _flash, _ornament, _keyBorder;
        [SerializeField] private TMP_Text _countdown, _status;
        [SerializeField] private Color _accent = Color.white;
        [SerializeField] private Color _muted = new Color(.48f, .49f, .51f);
        [SerializeField, Range(0, 1)] private float _cooldownBrightness = .2f;
        [SerializeField] private string _readyLabel = "READY";
        [SerializeField] private string _activeLabel = "ACTIVE";

        [Header("Motion")]
        [SerializeField, Min(.1f)] private float _breathPeriod = 2.6f;
        [SerializeField] private Vector2 _glowRange = new Vector2(.18f, .52f);
        [SerializeField, Min(.01f)] private float _activationTime = .23f, _completionTime = .48f;
        [SerializeField, Range(0, .3f)] private float _scaleBoost = .12f;
        [SerializeField, Range(0, 1)] private float _flashOpacity = .58f;

        [Header("Recovery sound")]
        [SerializeField] private AudioSource _audio;
        [SerializeField] private AudioClip _chime;
        [SerializeField, Range(0, 1)] private float _volume = .16f;

        private State _state;
        private float _pulseStart, _pulseDuration;
        private int _tenths = -1;
        private bool _awaitingReady;

        private void OnDisable()
        {
            _state = State.Initial;
            _awaitingReady = false;
            _pulseDuration = 0;
            _tenths = -1;
        }

        private StormGlyph _glyph;
        internal void PlayRecoveryChime()
        {
            if (_audio && _chime && _audio.isActiveAndEnabled) _audio.PlayOneShot(_chime, .26f);
        }

        internal void SetDivineArt(Source.Combat.DivineAstra art)
        {
            if (art == Source.Combat.DivineAstra.Strike) return;
            _accent = Source.Combat.DivineAstras.Tint(art);
            foreach (var label in GetComponentsInChildren<TMP_Text>(true))
                if (label.name == "Name")
                {
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 10;
                    label.text = Source.Combat.DivineAstras.Title(art).ToUpperInvariant();
                }
        }

        internal void SetStormArt(bool wind, bool herb = false)
        {
            _accent = wind ? new Color(.3f,1,.75f) : new Color(.79f,.57f,1);
            name = wind ? "VAYU" : "VAJRA";
            if (herb)
            {
                name = "SANJEEVANI";
                _accent = new Color(.41f,1,.48f);
                _activeLabel = "HEALING";
            }
            foreach (var label in GetComponentsInChildren<TMP_Text>(true))
            {
                if (herb && (label.name == "Name" || label.name == "Status"))
                {
                    var shadow = label.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = Color.black;
                    shadow.effectDistance = new Vector2(1.5f,-2);
                }
                if (label.name == "Binding") label.text = herb ? "H" : wind ? "V" : "C";
                if (label.name == "Name") label.text = name;
            }
            _icon.enabled = false;
            _glyph = new GameObject(name, typeof(RectTransform)).AddComponent<StormGlyph>();
            var rect = _glyph.rectTransform;
            rect.SetParent(_icon.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            _glyph.Herb = herb;
            _glyph.Wind = wind;
            _glyph.raycastTarget = false;
        }

        public void Activate() => SetState(State.Active);

        public void ShowUnavailable()
        {
            _awaitingReady = false;
            SetState(State.Unavailable);
        }

        public void Display(bool available, bool active, float remaining, float duration,
            float activeRemaining = 0f, float activeDuration = 0f)
        {
            State next = active ? State.Active : remaining > 0 ? State.Cooling :
                available ? State.Ready : State.Unavailable;
            SetState(next, active && activeDuration > 0);
            if (next == State.Cooling || (active && activeDuration > 0))
            {
                float seconds = active ? activeRemaining : remaining;
                float fraction = Mathf.Clamp01(seconds / Mathf.Max(.001f, active ? activeDuration : duration));
                _progress.fillAmount = active ? fraction : 1f - fraction;
                int tenths = Mathf.Max(1, Mathf.CeilToInt(seconds * 10f));
                if (tenths != _tenths)
                {
                    _tenths = tenths;
                    _countdown.SetText("{0}.{1}", (float)(tenths / 10), (float)(tenths % 10));
                }
            }
            if (_state == State.Ready || _pulseDuration > 0) Animate();
        }

        private void SetState(State next, bool showDuration = false)
        {
            if (_state == next) return;
            bool activate = next == State.Active && _state != State.Initial;
            bool complete = next == State.Ready && _awaitingReady;
            if (next == State.Cooling) _awaitingReady = true;
            if (next == State.Ready || next == State.Active) _awaitingReady = false;
            _state = next;

            bool muted = next == State.Unavailable;
            bool cooling = next == State.Cooling;
            Color tint = muted ? _muted : _accent;
            _icon.color = cooling || showDuration ? Color.Lerp(Color.black, tint, _cooldownBrightness) : tint;
            if (_glyph) _glyph.color = _icon.color;
            _progress.color = _keyBorder.color = _ornament.color = _glow.color = tint;
            _progress.fillAmount = muted ? 0 : 1;
            _status.color = tint;
            _status.text = next == State.Ready ? _readyLabel : next == State.Active ? _activeLabel : string.Empty;
            _countdown.enabled = cooling || showDuration;
            _countdown.text = string.Empty;
            _tenths = -1;
            if (muted || activate || complete)
            {
                _pulseStart = Time.unscaledTime;
                _pulseDuration = muted ? 0 : activate ? _activationTime : _completionTime;
                _flash.color = activate ? Color.white : tint;
                if (complete && _chime && _audio && _audio.isActiveAndEnabled)
                    _audio.PlayOneShot(_chime, _volume);
            }
            Animate();
        }

        private void Animate()
        {
            float time = Time.unscaledTime;
            float phase = _pulseDuration > 0 ? Mathf.Clamp01((time - _pulseStart) / _pulseDuration) : 1;
            if (phase >= 1) _pulseDuration = 0;
            float pulse = phase < 1 ? Mathf.Sin(phase * Mathf.PI) : 0;
            float glow = _state == State.Ready
                ? Mathf.Lerp(_glowRange.x, _glowRange.y, .5f + .5f * Mathf.Sin(time * 2f * Mathf.PI / _breathPeriod))
                : _state == State.Active ? _glowRange.y : 0;
            _glow.canvasRenderer.SetAlpha(Mathf.Max(glow, pulse));
            _flash.canvasRenderer.SetAlpha((1 - phase) * _flashOpacity);
            _medallion.localScale = Vector3.one * (1 + _scaleBoost * pulse);
        }
    }
}
