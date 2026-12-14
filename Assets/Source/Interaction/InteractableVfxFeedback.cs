using System;
using System.Collections;
using Effekseer;
using Source.Player;
using UnityEngine;

namespace Source.Interaction
{
    public enum InteractableVfxStyle
    {
        ClueInspect = 0,
        MechanismActivate = 1
    }

    /// <summary>
    /// Plays 3D visual effects (particle burst, glowing light pulse, emission flare,
    /// floating/spinning visual animation, and optional beam) when an Interactable is triggered.
    /// </summary>
    public class InteractableVfxFeedback : MonoBehaviour
    {
        public static event Action<string> OnStatusMessage;

        public static void PublishStatusMessage(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                OnStatusMessage?.Invoke(message);
            }
        }

        [Header("Binding")]
        [SerializeField] private Interactable _interactable;
        [SerializeField] private Transform _visualTransform;
        [SerializeField] private InteractableVfxStyle _style = InteractableVfxStyle.ClueInspect;

        [Header("Colors & Motion")]
        [SerializeField] private Color _accentColor = new Color(1.0f, 0.42f, 0.12f, 1f);
        [SerializeField] private float _idleBobAmplitude = 0.08f;
        [SerializeField] private float _idleSpinSpeed = 35f;
        [SerializeField] private float _activatedSpinSpeed = 240f;
        [SerializeField] private float _activatedLiftHeight = 0.35f;
        [SerializeField] private string _feedbackMessage;

        [Header("Effekseer Optional Overrides")]
        [SerializeField] private EffekseerEffectAsset _auraEffectOverride;
        [SerializeField] private EffekseerEffectAsset _burstEffectOverride;
        [SerializeField] private EffekseerEffectAsset _mechanismEffectOverride;

        private const string AuraEffectName = "InteractableAura";
        private const string BurstEffectName = "InteractableBurst";
        private const string MechanismEffectName = "MechanismActivation";

        private Light _pointLight;
        private ParticleSystem _burstParticles;
        private ParticleSystem _auraParticles;
        private GameObject _beamObject;
        private Material _visualMaterial;
        private EffekseerHandle _auraHandle;
        private bool _usingEffekseerVfx;

        private Vector3 _baseVisualLocalPos;
        private bool _hasTriggered;
        private float _activatedTime;

        private void Awake()
        {
            if (_interactable == null) _interactable = GetComponent<Interactable>();
            if (_visualTransform == null && transform.childCount > 1)
            {
                _visualTransform = transform.GetChild(1);
            }

            if (_visualTransform != null)
            {
                _baseVisualLocalPos = _visualTransform.localPosition;
                Renderer rend = _visualTransform.GetComponent<Renderer>();
                if (rend != null)
                {
                    _visualMaterial = rend.material;
                }
            }

            BuildRuntimeVfxRig();
        }

        private void OnEnable()
        {
            Interactable.OnInteracted += HandleInteracted;
        }

        private void OnDisable()
        {
            Interactable.OnInteracted -= HandleInteracted;
            EffekseerEffectHelper.StopGracefully(ref _auraHandle);
        }

        private void OnDestroy()
        {
            EffekseerEffectHelper.StopGracefully(ref _auraHandle);
        }

        private void Update()
        {
            Vector3 anchorWorld = _visualTransform != null
                ? _visualTransform.position
                : transform.TransformPoint(_baseVisualLocalPos + new Vector3(0f, 1.2f, 0f));

            bool isAvailable = _interactable == null || _interactable.IsQuestAvailable;

            if (_usingEffekseerVfx)
            {
                UpdateEffekseerAura(isAvailable, anchorWorld);
            }

            if (_visualTransform == null) return;

            if (!_hasTriggered)
            {
                if (isAvailable)
                {
                    float bob = Mathf.Sin(Time.time * 2.4f) * _idleBobAmplitude;
                    _visualTransform.localPosition = _baseVisualLocalPos + new Vector3(0f, bob, 0f);
                    _visualTransform.Rotate(Vector3.up, _idleSpinSpeed * Time.deltaTime, Space.Self);
                    if (_pointLight != null)
                    {
                        _pointLight.enabled = true;
                        _pointLight.intensity = 1.4f + Mathf.Sin(Time.time * 3.2f) * 0.45f;
                    }
                }
                else if (_pointLight != null)
                {
                    _pointLight.enabled = false;
                }
                return;
            }

            float elapsed = Time.time - _activatedTime;
            float liftT = Mathf.Clamp01(elapsed / 0.9f);
            float lift = Mathf.SmoothStep(0f, _activatedLiftHeight, liftT);
            float bobActive = Mathf.Sin(Time.time * 3.5f) * (_idleBobAmplitude * 0.6f);
            _visualTransform.localPosition = _baseVisualLocalPos + new Vector3(0f, lift + bobActive, 0f);
            _visualTransform.Rotate(Vector3.up, _activatedSpinSpeed * Time.deltaTime, Space.Self);

            if (_pointLight != null)
            {
                _pointLight.enabled = true;
                float flash = Mathf.Exp(-elapsed * 2.2f) * 5.0f;
                _pointLight.intensity = 2.6f + flash;
            }
        }

        private void HandleInteracted(Interactable interacted)
        {
            if (_hasTriggered || interacted == null) return;
            if (_interactable != null && interacted != _interactable) return;

            TriggerVfx();
        }

        private void UpdateEffekseerAura(bool isAvailable, Vector3 anchorWorld)
        {
            bool shouldPlayAura = isAvailable && !_hasTriggered;
            if (shouldPlayAura)
            {
                if (!_auraHandle.exists)
                {
                    _auraHandle = EffekseerEffectHelper.Play(
                        AuraEffectName,
                        anchorWorld,
                        uniformScale: 0.95f,
                        tint: _accentColor,
                        overrideAsset: _auraEffectOverride);
                }
                else
                {
                    _auraHandle.SetLocation(anchorWorld);
                }
            }
            else if (_auraHandle.exists)
            {
                EffekseerEffectHelper.StopGracefully(ref _auraHandle);
            }
        }

        public void TriggerVfx()
        {
            if (_hasTriggered) return;
            _hasTriggered = true;
            _activatedTime = Time.time;

            EffekseerEffectHelper.StopGracefully(ref _auraHandle);

            if (_visualMaterial != null)
            {
                _visualMaterial.EnableKeyword("_EMISSION");
                if (_visualMaterial.HasProperty("_EmissionColor"))
                {
                    _visualMaterial.SetColor("_EmissionColor", _accentColor * 2.8f);
                }
            }

            if (_pointLight != null)
            {
                _pointLight.enabled = true;
                _pointLight.intensity = 7.5f;
                _pointLight.range = 11f;
            }

            Vector3 burstWorld = _visualTransform != null
                ? _visualTransform.position
                : transform.TransformPoint(_baseVisualLocalPos + new Vector3(0f, 1.0f, 0f));

            bool playedEffekseer = false;
            if (_style == InteractableVfxStyle.MechanismActivate)
            {
                EffekseerHandle mechHandle = EffekseerEffectHelper.Play(
                    MechanismEffectName,
                    burstWorld,
                    uniformScale: 1.05f,
                    overrideAsset: _mechanismEffectOverride);
                playedEffekseer = mechHandle.exists;
            }
            else
            {
                EffekseerHandle burstHandle = EffekseerEffectHelper.Play(
                    BurstEffectName,
                    burstWorld,
                    uniformScale: 1.0f,
                    tint: _accentColor,
                    overrideAsset: _burstEffectOverride);
                playedEffekseer = burstHandle.exists;
            }

            if (!playedEffekseer)
            {
                if (_burstParticles != null) _burstParticles.Play(true);
                if (_auraParticles != null) _auraParticles.Play(true);
                if (_beamObject != null && _style == InteractableVfxStyle.MechanismActivate)
                {
                    StartCoroutine(AnimateBeamRoutine());
                }
            }

            if (!string.IsNullOrWhiteSpace(_feedbackMessage))
            {
                OnStatusMessage?.Invoke(_feedbackMessage);
            }
        }

        private IEnumerator AnimateBeamRoutine()
        {
            _beamObject.SetActive(true);
            Transform beamTr = _beamObject.transform;
            float elapsed = 0f;
            const float riseDuration = 0.75f;
            while (elapsed < riseDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / riseDuration));
                beamTr.localScale = new Vector3(0.45f, Mathf.Lerp(0.1f, 6.5f, u), 0.45f);
                beamTr.localPosition = _baseVisualLocalPos + new Vector3(0f, beamTr.localScale.y, 0f);
                yield return null;
            }
        }

        private void BuildRuntimeVfxRig()
        {
            Vector3 anchor = _visualTransform != null ? _baseVisualLocalPos : new Vector3(0f, 1.2f, 0f);

            GameObject lightGo = new GameObject("VfxPointLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = anchor + Vector3.up * 0.25f;
            _pointLight = lightGo.AddComponent<Light>();
            _pointLight.type = LightType.Point;
            _pointLight.color = _accentColor;
            _pointLight.range = 7.5f;
            _pointLight.intensity = 1.4f;
            _pointLight.shadows = LightShadows.None;

            _usingEffekseerVfx = EffekseerEffectHelper.HasAsset(AuraEffectName, _auraEffectOverride)
                || EffekseerEffectHelper.HasAsset(BurstEffectName, _burstEffectOverride)
                || EffekseerEffectHelper.HasAsset(MechanismEffectName, _mechanismEffectOverride);

            if (_usingEffekseerVfx)
            {
                return;
            }

            Material particleMat = CreateParticleMaterial();

            _burstParticles = CreateParticleSystem(
                "VfxBurstParticles",
                anchor,
                particleMat,
                loop: false,
                startSpeed: 4.8f,
                startSize: 0.28f,
                lifetime: 1.05f,
                burstCount: 45,
                rateOverTime: 0f,
                gravity: -2.2f);

            _auraParticles = CreateParticleSystem(
                "VfxAuraParticles",
                anchor,
                particleMat,
                loop: true,
                startSpeed: 1.4f,
                startSize: 0.16f,
                lifetime: 1.6f,
                burstCount: 0,
                rateOverTime: 18f,
                gravity: -0.6f);

            if (_style == InteractableVfxStyle.MechanismActivate)
            {
                _beamObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _beamObject.name = "VfxSuryaBeam";
                _beamObject.transform.SetParent(transform, false);
                _beamObject.transform.localPosition = anchor;
                _beamObject.transform.localScale = new Vector3(0.45f, 0.1f, 0.45f);
                Collider beamCol = _beamObject.GetComponent<Collider>();
                if (beamCol != null) Destroy(beamCol);

                Renderer beamRend = _beamObject.GetComponent<Renderer>();
                if (beamRend != null)
                {
                    Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    Material beamMat = new Material(lit);
                    Color beamColColor = new Color(_accentColor.r, _accentColor.g, _accentColor.b, 0.45f);
                    if (beamMat.HasProperty("_BaseColor")) beamMat.SetColor("_BaseColor", beamColColor);
                    beamMat.color = beamColColor;
                    beamMat.EnableKeyword("_EMISSION");
                    if (beamMat.HasProperty("_EmissionColor")) beamMat.SetColor("_EmissionColor", _accentColor * 2.2f);
                    beamRend.sharedMaterial = beamMat;
                }
                _beamObject.SetActive(false);
            }
        }

        private ParticleSystem CreateParticleSystem(
            string goName,
            Vector3 localPos,
            Material mat,
            bool loop,
            float startSpeed,
            float startSize,
            float lifetime,
            short burstCount,
            float rateOverTime,
            float gravity)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = loop;
            main.duration = 1.2f;
            main.startLifetime = lifetime;
            main.startSpeed = startSpeed;
            main.startSize = startSize;
            main.startColor = _accentColor;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = rateOverTime;
            if (burstCount > 0)
            {
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, burstCount) });
            }

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.45f;

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
            }

            return ps;
        }

        private Material CreateParticleMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", _accentColor);
            mat.color = _accentColor;
            return mat;
        }
    }
}
