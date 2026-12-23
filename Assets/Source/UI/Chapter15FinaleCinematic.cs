using System.Collections;
using System.Collections.Generic;
using Source.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Source.UI
{
    /// <summary>
    /// Grand ~2-minute (124 s) Coronation Finale Cinematic for Chapter XV (The Coronation).
    /// Features animated cinema letterbox bars, golden Diwali sky lanterns, shower of luminous
    /// flower petals, triumphant celebratory sky-blossom bursts, soft temple bells, smooth
    /// sweeping camera choreography across Ayodhya's throne dais &amp; hall, poetic story beats,
    /// graceful tribute credits, and a final "JAI SHREE RAM" dawn card.
    /// </summary>
    public sealed class Chapter15FinaleCinematic : MonoBehaviour
    {
        private const string PetalPath = "VFX/Effekseer/Textures/fx_ember_petal";
        private const string PuffPath = "VFX/Effekseer/Textures/fx_flame_puff";
        private const string SparkPath = "VFX/Effekseer/Textures/fx_spark_needle";
        private const string GlowPath = "VFX/Effekseer/Textures/fx_soft_glow";
        private const string RayPath = "VFX/Effekseer/Textures/fx_beam_ray";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private Camera _cam;
        private TMP_Text _header;
        private TMP_Text _caption;
        private TMP_Text _controls;
        private CanvasGroup _fade;
        private AudioSource _audio;
        private AudioClip _bell;
        private Transform _rama;
        private Transform _sita;
        private Transform _crown;
        private Vector3 _dais;

        private Canvas _cinemaCanvas;
        private RectTransform _topBar;
        private RectTransform _botBar;
        private TMP_Text _centerTitle;
        private TMP_Text _centerSubtitle;
        private CanvasGroup _titleGroup;

        private readonly List<Material> _ownedMats = new();
        private readonly List<GameObject> _spawned = new();
        private readonly List<(Transform tr, Vector3 basePos, float speed, float sway)> _lanterns = new();
        private ParticleSystem _petalRain;
        private ParticleSystem _goldMotes;
        private Material _sparkMat;
        private Material _petalMat;
        private Material _puffMat;
        private Mesh _quadMesh;

        private bool _skipShot;
        private bool _skipAll;
        private float _barAmount;
        private float _targetBar;
        private float _elapsed;

        public static IEnumerator Play(
            MonoBehaviour host,
            Camera cam,
            TMP_Text header,
            TMP_Text caption,
            TMP_Text controls,
            CanvasGroup fade,
            AudioSource audio,
            AudioClip bell,
            Transform rama,
            Transform sita,
            Transform crown,
            Vector3 dais)
        {
            if (host == null || cam == null) yield break;
            if (!host.TryGetComponent<Chapter15FinaleCinematic>(out var fin))
                fin = host.gameObject.AddComponent<Chapter15FinaleCinematic>();
            yield return fin.RunSequence(cam, header, caption, controls, fade, audio, bell, rama, sita, crown, dais);
        }

        private IEnumerator RunSequence(
            Camera cam, TMP_Text header, TMP_Text caption, TMP_Text controls, CanvasGroup fade,
            AudioSource audio, AudioClip bell, Transform rama, Transform sita, Transform crown, Vector3 dais)
        {
            _cam = cam;
            _header = header;
            _caption = caption;
            _controls = controls;
            _fade = fade;
            _audio = audio;
            _bell = bell;
            _rama = rama;
            _sita = sita;
            _crown = crown;
            _dais = dais;

            BuildCinemaOverlay();
            BuildFinaleWorldEffects();

            // Gently lower BGM slightly during poetic climax so bells & mood breathe cleanly
            GameAudioManager.Instance?.SetDialogueDuck(false);
            if (_header != null) _header.text = "EPILOGUE   •   RAMA RAJYA";
            if (_controls != null) _controls.text = Touchscreen.current != null
                ? "TAP LEFT   Skip beat       •       TAP RIGHT   Skip to end"
                : "ENTER   Skip Beat       •       SPACE   Skip to End";
            _targetBar = 1f;
            float baseFov = _cam.fieldOfView;

            // Total planned runtime: 14 + 16 + 15 + 16 + 18 + 17 + 18 + 10 = 124 seconds (2:04)
            RingBell(0.7f);

            // --- ACT I: The Sacred Consecration (14s) ---
            if (!_skipAll)
            {
                yield return Beat(
                    "Fourteen years of sorrow end beneath a single sunrise.",
                    7f,
                    _dais + new Vector3(-4.2f, 2.2f, -6.5f),
                    _dais + new Vector3(-1.4f, 1.9f, -3.9f),
                    _dais + Vector3.up * 1.45f,
                    50f, 44f,
                    u => SpawnBurstInterval(u, 0.25f, () => SpawnFirework(_dais + new Vector3(Random.Range(-6f, 6f), 6.5f, Random.Range(2f, 6f)), new Color(1f, 0.85f, 0.30f), 26)));
                yield return Beat(
                    "VASHISHTHA     Hail Rama, King of Ayodhya — guardian of Dharma.",
                    7f,
                    _dais + new Vector3(2.8f, 2.4f, -4.8f),
                    _dais + new Vector3(0.2f, 2.8f, -5.8f),
                    _dais + Vector3.up * 1.55f,
                    44f, 48f);
            }

            // --- ACT II: A Kingdom Rekindled (16s) ---
            if (!_skipAll)
            {
                RingBell(0.55f);
                yield return Beat(
                    "Across every courtyard, every threshold, every river bank — Ayodhya lights its lamps.",
                    8f,
                    _dais + new Vector3(0f, 3.2f, -7.2f),
                    _dais + new Vector3(-6.2f, 5.4f, -13.5f),
                    _dais + Vector3.up * 1.8f,
                    48f, 56f,
                    u => AnimateLanternBoost(1.2f));
                yield return Beat(
                    "This is the first Deepavali — light keeping its promise over darkness.",
                    8f,
                    _dais + new Vector3(-6.2f, 5.4f, -13.5f),
                    _dais + new Vector3(5.8f, 5.8f, -14.2f),
                    _dais + Vector3.up * 2.1f,
                    56f, 56f);
            }

            // --- ACT III: The Brotherhood (15s) ---
            if (!_skipAll)
            {
                yield return Beat(
                    "Bharata sets down the sandals he guarded for fourteen silent winters.",
                    7.5f,
                    _dais + new Vector3(5.2f, 2.3f, -5.2f),
                    _dais + new Vector3(3.4f, 2.0f, -2.5f),
                    _dais + Vector3.up * 1.35f,
                    50f, 46f);
                yield return Beat(
                    "Lakshmana stands unyielding at his brother's side, as he did through every shadow.",
                    7.5f,
                    _dais + new Vector3(-3.6f, 2.1f, -2.8f),
                    _dais + new Vector3(-5.0f, 2.6f, -5.6f),
                    _dais + Vector3.up * 1.35f,
                    46f, 50f);
            }

            // --- ACT IV: Devotion Eternal (16s) ---
            if (!_skipAll)
            {
                RingBell(0.6f);
                yield return Beat(
                    "HANUMAN     Ask of me any kingdom, my Lord — I ask only for your name in my heart.",
                    8f,
                    _dais + new Vector3(-1.8f, 1.8f, -4.4f),
                    _dais + new Vector3(0.4f, 2.1f, -3.4f),
                    _dais + new Vector3(0.25f, 1.55f, 0f),
                    46f, 42f);
                yield return Beat(
                    "SITA     May this throne shelter the gentle, the weary, and the forgotten.",
                    8f,
                    _dais + new Vector3(1.8f, 2.2f, -3.2f),
                    _dais + new Vector3(0.1f, 3.0f, -5.4f),
                    _dais + new Vector3(0.25f, 1.6f, 0f),
                    42f, 48f);
            }

            // --- ACT V: Echoes of the Journey (18s) ---
            if (!_skipAll)
            {
                yield return Beat(
                    "From Mithila's sacred bow to the shadowed forests of Dandaka...",
                    6f,
                    _dais + new Vector3(0f, 2.6f, -5.5f),
                    _dais + new Vector3(0f, 3.8f, -11.5f),
                    _dais + Vector3.up * 1.8f,
                    50f, 55f);
                yield return Beat(
                    "...across the endless ocean, over stones carried on faith, into the fire of Lanka...",
                    6f,
                    _dais + new Vector3(0f, 3.8f, -11.5f),
                    _dais + new Vector3(-4.8f, 4.9f, -16.8f),
                    _dais + Vector3.up * 2.4f,
                    55f, 58f,
                    u => SpawnBurstInterval(u, 0.35f, () => SpawnFirework(_dais + new Vector3(Random.Range(-10f, 10f), Random.Range(7f, 11f), Random.Range(-4f, 6f)), new Color(1f, 0.62f, 0.24f), 22)));
                yield return Beat(
                    "...every trial brought light closer to home.",
                    6f,
                    _dais + new Vector3(-4.8f, 4.9f, -16.8f),
                    _dais + new Vector3(4.5f, 4.6f, -16.0f),
                    _dais + Vector3.up * 2.2f,
                    58f, 56f);
            }

            // --- ACT VI: Sky of Golden Lanterns & Celebration (17s) ---
            if (!_skipAll)
            {
                RingBell(0.75f);
                yield return Beat(
                    "All of Ayodhya breathes as one — Rama Rajya has dawned.",
                    8.5f,
                    _dais + new Vector3(0f, 2.4f, -14.5f),
                    _dais + new Vector3(0f, 6.8f, -19.5f),
                    _dais + Vector3.up * 4.5f,
                    58f, 62f,
                    u => SpawnBurstInterval(u, 0.16f, () =>
                    {
                        Color[] palette =
                        {
                            new Color(1f, 0.86f, 0.32f),
                            new Color(1f, 0.50f, 0.18f),
                            new Color(1f, 0.96f, 0.82f),
                            new Color(0.98f, 0.38f, 0.42f)
                        };
                        Color c = palette[Random.Range(0, palette.Length)];
                        SpawnFirework(_dais + new Vector3(Random.Range(-12f, 12f), Random.Range(6.5f, 13.0f), Random.Range(-6f, 8f)), c, 32);
                    }));
                yield return Beat(
                    "Where Dharma walks, darkness cannot remain.",
                    8.5f,
                    _dais + new Vector3(0f, 6.8f, -19.5f),
                    _dais + new Vector3(2.8f, 8.2f, -21.0f),
                    _dais + Vector3.up * 5.2f,
                    62f, 60f,
                    u => SpawnBurstInterval(u, 0.20f, () => SpawnFirework(_dais + new Vector3(Random.Range(-11f, 11f), Random.Range(7f, 13.5f), Random.Range(-5f, 7f)), new Color(1f, 0.88f, 0.36f), 28)));
            }

            // --- ACT VII: Graceful Tribute Credits (18s) ---
            if (!_skipAll)
            {
                if (_caption != null) _caption.text = "";
                yield return ShowCenterCard("PROJECT AYODHYA", "THE EPIC OF RAMAYANA", 4.8f,
                    _dais + new Vector3(2.8f, 8.2f, -21.0f), _dais + new Vector3(-2.5f, 7.6f, -20.5f), _dais + Vector3.up * 4.5f);
                if (!_skipAll)
                    yield return ShowCenterCard("IN REVERENCE", "TO MAHARISHI VALMIKI'S TIMELESS EPIC", 4.5f,
                        _dais + new Vector3(-2.5f, 7.6f, -20.5f), _dais + new Vector3(-1.2f, 6.0f, -17.5f), _dais + Vector3.up * 3.8f);
                if (!_skipAll)
                    yield return ShowCenterCard("RAMA   •   SITA", "LAKSHMANA   •   HANUMAN", 4.5f,
                        _dais + new Vector3(-1.2f, 6.0f, -17.5f), _dais + new Vector3(0.8f, 4.6f, -14.0f), _dais + Vector3.up * 2.8f);
                if (!_skipAll)
                    yield return ShowCenterCard("THANK YOU", "FOR WALKING THE PATH OF DHARMA", 4.2f,
                        _dais + new Vector3(0.8f, 4.6f, -14.0f), _dais + new Vector3(0f, 3.8f, -12.0f), _dais + Vector3.up * 2.2f);
            }

            // --- ACT VIII: Dawn Eternal Final Card (10s -> hold until player taps) ---
            RingBell(0.85f);
            _targetBar = 0.72f;
            if (_header != null) _header.text = "CAMPAIGN COMPLETE";
            if (_caption != null) _caption.text = "Rama and Sita reign in Ayodhya — light endures.";
            if (_controls != null) _controls.text = Touchscreen.current != null
                ? "TAP LEFT   •   RETURN TO MENU          TAP RIGHT   •   REPLAY CHAPTER XV"
                : "ENTER / E / TAP   •   RETURN TO MENU          R   •   REPLAY CHAPTER XV";
            if (_centerTitle != null) _centerTitle.text = "JAI SHREE RAM";
            if (_centerSubtitle != null) _centerSubtitle.text = "DHARMA TRIUMPHS";

            Vector3 finalFrom = _dais + new Vector3(0f, 3.8f, -12.0f);
            Vector3 finalTo = _dais + new Vector3(0f, 5.2f, -16.5f);
            float tEnd = 0f;
            while (true)
            {
                tEnd += Time.deltaTime;
                float u = Mathf.Clamp01(tEnd / 10f);
                _cam.transform.position = Vector3.Lerp(finalFrom, finalTo, Mathf.SmoothStep(0f, 1f, u));
                _cam.transform.LookAt(_dais + Vector3.up * 2.2f);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, baseFov, Time.deltaTime * 1.5f);
                if (_titleGroup != null) _titleGroup.alpha = Mathf.MoveTowards(_titleGroup.alpha, 1f, Time.deltaTime * 1.1f);
                SpawnBurstInterval(Mathf.Repeat(tEnd * 0.1f, 1f), 0.35f, () => SpawnFirework(_dais + new Vector3(Random.Range(-10f, 10f), Random.Range(7.5f, 12.5f), Random.Range(-4f, 6f)), new Color(1f, 0.85f, 0.30f), 22));
                TickCinemaFrame();

                var k = Keyboard.current;
                if (tEnd > 0.8f && k != null && k.rKey.wasPressedThisFrame)
                {
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                    yield break;
                }
                if (tEnd > 0.8f && ((k != null && (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) || PointerTapped()))
                {
                    SceneManager.LoadScene("Menu");
                    yield break;
                }
                yield return null;
            }
        }

        private float _lastBurstBucket = -1f;
        private void SpawnBurstInterval(float u, float step, System.Action fire)
        {
            float bucket = Mathf.Floor(u / step);
            if (!Mathf.Approximately(bucket, _lastBurstBucket))
            {
                _lastBurstBucket = bucket;
                fire?.Invoke();
            }
        }

        private IEnumerator Beat(string line, float seconds, Vector3 eyeFrom, Vector3 eyeTo, Vector3 target,
            float fovFrom, float fovTo, System.Action<float> onTick = null)
        {
            _skipShot = false;
            _lastBurstBucket = -1f;
            if (_caption != null) _caption.text = line;
            if (_titleGroup != null) _titleGroup.alpha = 0f;

            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                ReadSkipKeys();
                if (_skipShot || _skipAll) break;
                float u = Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, seconds));
                _cam.transform.position = Vector3.Lerp(eyeFrom, eyeTo, u);
                _cam.transform.LookAt(target);
                _cam.fieldOfView = Mathf.Lerp(fovFrom, fovTo, u);
                onTick?.Invoke(t / Mathf.Max(0.01f, seconds));
                TickCinemaFrame();
                yield return null;
            }
        }

        private IEnumerator ShowCenterCard(string title, string subtitle, float seconds, Vector3 eyeFrom, Vector3 eyeTo, Vector3 target)
        {
            _skipShot = false;
            if (_centerTitle != null) _centerTitle.text = title;
            if (_centerSubtitle != null) _centerSubtitle.text = subtitle;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                ReadSkipKeys();
                if (_skipShot || _skipAll) break;
                float raw = t / Mathf.Max(0.01f, seconds);
                float u = Mathf.SmoothStep(0f, 1f, raw);
                _cam.transform.position = Vector3.Lerp(eyeFrom, eyeTo, u);
                _cam.transform.LookAt(target);
                float a = Mathf.Clamp01(Mathf.Min(raw / 0.22f, (1f - raw) / 0.22f));
                if (_titleGroup != null) _titleGroup.alpha = a;
                TickCinemaFrame();
                yield return null;
            }
            if (_titleGroup != null) _titleGroup.alpha = 0f;
        }

        private void ReadSkipKeys()
        {
            if (AdventureTouchControls.Tapped)
            {
                if (Touchscreen.current.primaryTouch.position.ReadValue().x >= Screen.width*.5f) _skipAll = true;
                else _skipShot = true;
            }
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.enterKey.wasPressedThisFrame) _skipShot = true;
                if (k.spaceKey.wasPressedThisFrame) _skipAll = true;
            }
        }

        private static bool PointerTapped()
        {
            var p = Pointer.current;
            return p != null && p.press.wasPressedThisFrame;
        }

        private void RingBell(float vol)
        {
            if (_audio != null && _bell != null) _audio.PlayOneShot(_bell, vol);
        }

        private float _lanternBoost = 1f;
        private void AnimateLanternBoost(float mult) => _lanternBoost = mult;

        private void TickCinemaFrame()
        {
            float dt = Time.deltaTime;
            _elapsed += dt;

            // Smooth letterbox cinema bars
            _barAmount = Mathf.MoveTowards(_barAmount, _targetBar, dt * 1.4f);
            float h = 112f * _barAmount;
            if (_topBar != null) _topBar.sizeDelta = new Vector2(0f, h);
            if (_botBar != null) _botBar.sizeDelta = new Vector2(0f, h);

            // Drift golden lanterns upward gracefully, wrapping cleanly
            for (int i = 0; i < _lanterns.Count; i++)
            {
                var l = _lanterns[i];
                if (l.tr == null) continue;
                Vector3 p = l.tr.position;
                p.y += l.speed * _lanternBoost * dt;
                p.x = l.basePos.x + Mathf.Sin(_elapsed * 0.65f + l.sway) * 0.85f;
                p.z = l.basePos.z + Mathf.Cos(_elapsed * 0.55f + l.sway) * 0.65f;
                if (p.y > _dais.y + 15f) p.y = _dais.y - 0.2f;
                l.tr.position = p;
                if (_cam != null) l.tr.rotation = _cam.transform.rotation;
            }

            if (_fade != null && _fade.alpha > 0f)
                _fade.alpha = Mathf.MoveTowards(_fade.alpha, 0f, dt * 1.5f);
        }

        private void BuildCinemaOverlay()
        {
            var cGo = new GameObject("FinaleCinemaOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            cGo.transform.SetParent(transform, false);
            _cinemaCanvas = cGo.GetComponent<Canvas>();
            _cinemaCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _cinemaCanvas.sortingOrder = 260;

            var scaler = cGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Top letterbox bar
            var tGo = new GameObject("LetterboxTop", typeof(RectTransform), typeof(Image));
            tGo.transform.SetParent(cGo.transform, false);
            _topBar = tGo.GetComponent<RectTransform>();
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.sizeDelta = new Vector2(0f, 0f);
            tGo.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.02f, 0.94f);
            tGo.GetComponent<Image>().raycastTarget = false;

            // Bottom letterbox bar
            var bGo = new GameObject("LetterboxBottom", typeof(RectTransform), typeof(Image));
            bGo.transform.SetParent(cGo.transform, false);
            _botBar = bGo.GetComponent<RectTransform>();
            _botBar.anchorMin = new Vector2(0f, 0f);
            _botBar.anchorMax = new Vector2(1f, 0f);
            _botBar.pivot = new Vector2(0.5f, 0f);
            _botBar.sizeDelta = new Vector2(0f, 0f);
            bGo.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.02f, 0.94f);
            bGo.GetComponent<Image>().raycastTarget = false;

            // Center title / credits card
            var card = new GameObject("CenterTribute", typeof(RectTransform), typeof(CanvasGroup));
            card.transform.SetParent(cGo.transform, false);
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.1f, 0.36f);
            crt.anchorMax = new Vector2(0.9f, 0.68f);
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            _titleGroup = card.GetComponent<CanvasGroup>();
            _titleGroup.alpha = 0f;
            _titleGroup.interactable = false;
            _titleGroup.blocksRaycasts = false;

            var titleGo = new GameObject("TributeTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(card.transform, false);
            RoyalFrame.Fit(titleGo.GetComponent<RectTransform>(), 0f, 0.44f, 1f, 1f);
            _centerTitle = titleGo.GetComponent<TMP_Text>();
            _centerTitle.alignment = TextAlignmentOptions.Center;
            _centerTitle.characterSpacing = 12f;
            RoyalFrame.Type(_centerTitle, RoyalFrame.Gold, 76f);
            _centerTitle.fontStyle = FontStyles.Bold;
            _centerTitle.raycastTarget = false;

            var subGo = new GameObject("TributeSubtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(card.transform, false);
            RoyalFrame.Fit(subGo.GetComponent<RectTransform>(), 0f, 0.08f, 1f, 0.46f);
            _centerSubtitle = subGo.GetComponent<TMP_Text>();
            _centerSubtitle.alignment = TextAlignmentOptions.Center;
            _centerSubtitle.characterSpacing = 7f;
            RoyalFrame.Type(_centerSubtitle, RoyalFrame.Ivory, 28f);
            _centerSubtitle.raycastTarget = false;

            _spawned.Add(cGo);
        }

        private Material MakeAddMat(string path, Color tint)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(s) { hideFlags = HideFlags.DontSave };
            var tex = Resources.Load<Texture2D>(path);
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            }
            if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, tint);
            if (m.HasProperty(ColorId)) m.SetColor(ColorId, tint);
            // Enable true transparent additive blending (same verified URP settings as Chapter9FlightVfx!)
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = 3050;
            _ownedMats.Add(m);
            return m;
        }

        private void BuildFinaleWorldEffects()
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _quadMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);

            _petalMat = MakeAddMat(PetalPath, new Color(1f, 0.80f, 0.30f, 0.90f));
            _sparkMat = MakeAddMat(SparkPath, new Color(1f, 0.92f, 0.56f, 1.0f));
            _puffMat = MakeAddMat(PuffPath, new Color(1f, 0.72f, 0.24f, 0.50f));
            var beamMat = MakeAddMat(RayPath, new Color(1f, 0.86f, 0.34f, 0.16f));
            var glowMat = MakeAddMat(GlowPath, new Color(1f, 0.78f, 0.24f, 0.72f));

            // 1. Sacred golden sunbeam crowning Rama & Sita
            var beam = new GameObject("FinaleCrownBeam", typeof(MeshFilter), typeof(MeshRenderer));
            beam.transform.position = _dais + Vector3.up * 6.5f;
            beam.transform.localScale = new Vector3(4.2f, 14f, 1f);
            beam.GetComponent<MeshFilter>().sharedMesh = _quadMesh;
            beam.GetComponent<MeshRenderer>().sharedMaterial = beamMat;
            _spawned.Add(beam);

            // Wake idle poses on nearby court characters so nobody freezes in T-pose
            foreach (var anim in Object.FindObjectsByType<Animator>())
            {
                if (anim == null || !anim.gameObject.activeInHierarchy) continue;
                if (Vector3.Distance(anim.transform.position, _dais) < 20f)
                {
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    anim.enabled = true;
                }
            }

            // 2. Soft continuous golden petal rain showering over the throne dais
            var pGo = new GameObject("FinalePetalRain");
            pGo.transform.position = _dais + new Vector3(0f, 10.5f, -1.5f);
            _petalRain = pGo.AddComponent<ParticleSystem>();
            var pm = _petalRain.main;
            pm.loop = true;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(4.2f, 6.2f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            pm.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
            pm.gravityModifier = 0.08f;
            pm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.35f), new Color(1f, 0.52f, 0.32f));
            pm.maxParticles = 140;
            pm.simulationSpace = ParticleSystemSimulationSpace.World;
            var pem = _petalRain.emission; pem.rateOverTime = 28f;
            var psh = _petalRain.shape; psh.shapeType = ParticleSystemShapeType.Box; psh.scale = new Vector3(14f, 1f, 12f);
            _petalRain.GetComponent<ParticleSystemRenderer>().sharedMaterial = _petalMat;
            _spawned.Add(pGo);

            // 3. Ascending golden sacred motes around dais
            var mGo = new GameObject("FinaleGoldMotes");
            mGo.transform.position = _dais + new Vector3(0f, 0.4f, 0f);
            _goldMotes = mGo.AddComponent<ParticleSystem>();
            var mm = _goldMotes.main;
            mm.loop = true;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 4.5f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.2f);
            mm.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.32f);
            mm.startColor = new Color(1f, 0.90f, 0.46f, 0.9f);
            mm.maxParticles = 90;
            mm.simulationSpace = ParticleSystemSimulationSpace.World;
            var mem = _goldMotes.emission; mem.rateOverTime = 24f;
            var msh = _goldMotes.shape; msh.shapeType = ParticleSystemShapeType.Circle; msh.radius = 6.5f;
            msh.rotation = new Vector3(-90f, 0f, 0f);
            _goldMotes.GetComponent<ParticleSystemRenderer>().sharedMaterial = _petalMat;
            _spawned.Add(mGo);

            // 4. 28 Floating golden Diwali sky lanterns rising gracefully across Ayodhya hall!
            var rng = new System.Random(1500);
            for (int i = 0; i < 28; i++)
            {
                var lGo = new GameObject($"FinaleLantern_{i}", typeof(MeshFilter), typeof(MeshRenderer));
                float rx = (float)(rng.NextDouble() * 22.0 - 11.0);
                float rz = (float)(rng.NextDouble() * 18.0 - 12.0);
                float ry = (float)(rng.NextDouble() * 12.0);
                Vector3 bp = _dais + new Vector3(rx, ry, rz);
                lGo.transform.position = bp;
                lGo.transform.localScale = Vector3.one * (0.55f + (float)rng.NextDouble() * 0.45f);
                lGo.GetComponent<MeshFilter>().sharedMesh = _quadMesh;
                lGo.GetComponent<MeshRenderer>().sharedMaterial = glowMat;
                _lanterns.Add((lGo.transform, bp, 0.32f + (float)rng.NextDouble() * 0.42f, (float)rng.NextDouble() * 6.28f));
                _spawned.Add(lGo);
            }

            // Warm celebratory throne light
            var lightGo = new GameObject("FinaleThroneLight");
            lightGo.transform.position = _dais + Vector3.up * 4.5f;
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.range = 24f;
            lt.intensity = 4.2f;
            lt.color = new Color(1f, 0.80f, 0.36f);
            _spawned.Add(lightGo);
        }

        private void SpawnFirework(Vector3 pos, Color color, int count)
        {
            var go = new GameObject("FinaleFirework");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.2f, 7.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.gravityModifier = 0.22f;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.25f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.3f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 2.8f;
            rend.velocityScale = 0.12f;
            rend.sharedMaterial = _sparkMat;

            // Warm soft center flash puff
            var puff = new GameObject("FWCore", typeof(MeshFilter), typeof(MeshRenderer));
            puff.transform.SetParent(go.transform, false);
            puff.transform.localScale = Vector3.one * 2.6f;
            puff.GetComponent<MeshFilter>().sharedMesh = _quadMesh;
            puff.GetComponent<MeshRenderer>().sharedMaterial = _puffMat;
            StartCoroutine(FadeQuick(puff, 0.45f));

            ps.Play();
        }

        private IEnumerator FadeQuick(GameObject go, float duration)
        {
            var r = go.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            for (float t = 0f; t < duration && go != null; t += Time.deltaTime)
            {
                float u = t / duration;
                go.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, 4.2f, u);
                Color c = new Color(1f, 0.85f, 0.35f, (1f - u) * 0.7f);
                mpb.SetColor(BaseColorId, c);
                mpb.SetColor(ColorId, c);
                if (r != null) r.SetPropertyBlock(mpb);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private void OnDestroy()
        {
            foreach (var obj in _spawned)
                if (obj != null) Destroy(obj);
            _spawned.Clear();
            foreach (var mat in _ownedMats)
                if (mat != null) Destroy(mat);
            _ownedMats.Clear();
        }
    }
}
