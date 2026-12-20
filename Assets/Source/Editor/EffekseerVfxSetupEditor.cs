using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Effekseer;
using EffekseerTool;
using EffekseerTool.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using EffData = EffekseerTool.Data;
using AlphaBlendType = EffekseerTool.Data.AlphaBlendType;

namespace Source.Editor
{
    /// <summary>
    /// Configures EffekseerSettings, registers EffekseerURPRenderPassFeature on active URP Renderers,
    /// configures procedural VFX textures, and authors Project Ayodhya's multi-layered .efkefc/.asset effects.
    /// </summary>
    public static class EffekseerVfxSetupEditor
    {
        private const string EffekseerFolder = "Assets/Resources/VFX/Effekseer";
        private const string TexturesFolder = "Assets/Resources/VFX/Effekseer/Textures";
        private const string EffekseerSettingsPath = "Assets/Settings/EffekseerSettings.asset";
        private const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string MobileRendererPath = "Assets/Settings/Mobile_Renderer.asset";

        private const string TexSoftGlow = "Textures/fx_soft_glow.png";
        private const string TexSparkStreak = "Textures/fx_spark_streak.png";
        private const string TexShockwaveRing = "Textures/fx_shockwave_ring.png";
        private const string TexEmberPetal = "Textures/fx_ember_petal.png";
        private const string TexBeamRay = "Textures/fx_beam_ray.png";
        private const string TexArcaneMandala = "Textures/fx_arcane_mandala.png";
        private const string TexSuryaGroundMandala = "Textures/SuryaGroundMandala.png";
        private const string TexSlashArc = "Textures/fx_slash_arc.png";
        private const string TexFlamePuff = "Textures/fx_flame_puff.png";
        private const string TexDustRing = "Textures/fx_dust_ring.png";
        private const string TexSparkNeedle = "Textures/fx_spark_needle.png";
        private const string SourcesBackupFolder = "Tools/EffekseerSources";
        private const string AutoSetupSessionKey = "ProjectAyodhya_EffekseerAutoSetupRan_v4";

        [InitializeOnLoadMethod]
        private static void ScheduleAutoSetupIfMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
                if (SessionState.GetBool(AutoSetupSessionKey, false)) return;

                bool hasSettings = AssetDatabase.LoadAssetAtPath<EffekseerSettings>(EffekseerSettingsPath) != null;
                bool hasEffects = AssetDatabase.LoadAssetAtPath<EffekseerEffectAsset>(EffekseerFolder + "/DivineAstraImpact.asset") != null
                    && AssetDatabase.LoadAssetAtPath<EffekseerEffectAsset>(EffekseerFolder + "/HeavyGroundSlam.asset") != null
                    && AssetDatabase.LoadAssetAtPath<EffekseerEffectAsset>(EffekseerFolder + "/ParryClashFlash.asset") != null;
                bool hasUrpFeature = HasUrpFeature(PcRendererPath) && HasUrpFeature(MobileRendererPath);
                if (hasSettings && hasEffects && hasUrpFeature) return;

                SessionState.SetBool(AutoSetupSessionKey, true);
                SetupEffekseerVfxSystem();
            };
        }

        [MenuItem("Project Ayodhya/Setup Effekseer VFX System")]
        public static void SetupEffekseerVfxSystem()
        {
            EnsureFolders();
            GenerateCombatVfxTexturesIfMissing();
            ConfigureVfxTextures();
            EffekseerSettings settings = EnsureEffekseerSettings();
            EnsureUrpRenderPassFeature(PcRendererPath);
            EnsureUrpRenderPassFeature(MobileRendererPath);
            GenerateAllEffekseerEffects();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "[Project Ayodhya] Effekseer VFX system configured cleanly: " +
                settings.name + " (RendererType=" + settings.RendererType + "), " +
                "URP Renderer Features updated, and 18 .efk/.asset effects generated in " + EffekseerFolder);
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets", "Settings");
            CreateFolderIfMissing("Assets", "Resources");
            CreateFolderIfMissing("Assets/Resources", "VFX");
            CreateFolderIfMissing("Assets/Resources/VFX", "Effekseer");
            CreateFolderIfMissing("Assets/Resources/VFX/Effekseer", "Textures");
        }

        private static void CreateFolderIfMissing(string parent, string folderName)
        {
            string combined = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static void ConfigureVfxTextures()
        {
            if (!Directory.Exists(TexturesFolder)) return;

            string[] files = Directory.GetFiles(TexturesFolder, "*.png");
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace('\\', '/');
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Default)
                {
                    importer.textureType = TextureImporterType.Default;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.wrapMode = TextureWrapMode.Clamp;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }
                if (dirty) importer.SaveAndReimport();
            }
        }

        private static EffekseerSettings EnsureEffekseerSettings()
        {
            EffekseerSettings settings = AssetDatabase.LoadAssetAtPath<EffekseerSettings>(EffekseerSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<EffekseerSettings>();
                AssetDatabase.CreateAsset(settings, EffekseerSettingsPath);
            }

            // Unity compute-shader renderer avoids macOS Metal GetNativeTexturePtr issues and pairs cleanly with URP.
            settings.RendererType = EffekseerRendererType.Unity;
            settings.drawInSceneView = true;
            settings.MaintainGammaColorInLinearSpace = true;
            settings.enableDistortion = true;
            settings.enableDepth = true;
            settings.effectInstances = Mathf.Max(settings.effectInstances, 8192);
            settings.maxSquares = Mathf.Max(settings.maxSquares, 8192);
            EditorUtility.SetDirty(settings);

            List<UnityEngine.Object> preloaded = PlayerSettings.GetPreloadedAssets().ToList();
            bool hasSettings = preloaded.Any(o => o == settings);
            preloaded.RemoveAll(o => o is EffekseerSettings && o != settings);
            if (!hasSettings)
            {
                preloaded.Add(settings);
                PlayerSettings.SetPreloadedAssets(preloaded.ToArray());
            }

            return settings;
        }

        private static bool HasUrpFeature(string rendererAssetPath)
        {
            ScriptableRendererData rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererAssetPath);
            if (rendererData == null) return true;
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                if (rendererData.rendererFeatures[i] is EffekseerURPRenderPassFeature) return true;
            }
            return false;
        }

        private static void EnsureUrpRenderPassFeature(string rendererAssetPath)
        {
            ScriptableRendererData rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererAssetPath);
            if (rendererData == null)
            {
                Debug.LogWarning("[Project Ayodhya] URP Renderer Data not found at " + rendererAssetPath);
                return;
            }

            if (HasUrpFeature(rendererAssetPath)) return;

            EffekseerURPRenderPassFeature feature = ScriptableObject.CreateInstance<EffekseerURPRenderPassFeature>();
            feature.name = nameof(EffekseerURPRenderPassFeature);
            feature.hideFlags |= HideFlags.HideInHierarchy;
            feature.LayerMask = ~0;

            AssetDatabase.AddObjectToAsset(feature, rendererData);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            SerializedObject so = new SerializedObject(rendererData);
            SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
            SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");

            int idx = featuresProp.arraySize;
            featuresProp.InsertArrayElementAtIndex(idx);
            featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = feature;

            if (mapProp != null)
            {
                int mapIdx = mapProp.arraySize;
                mapProp.InsertArrayElementAtIndex(mapIdx);
                mapProp.GetArrayElementAtIndex(mapIdx).longValue = localId;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            rendererData.SetDirty();
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(rendererData);
        }

        private static void GenerateCombatVfxTexturesIfMissing()
        {
            string mandalaPath = Path.Combine(TexturesFolder, "fx_arcane_mandala.png");
            if (!File.Exists(mandalaPath))
            {
                Texture2D mandala = GenerateMandalaTexture(256);
                File.WriteAllBytes(mandalaPath, mandala.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(mandala);
            }

            string slashPath = Path.Combine(TexturesFolder, "fx_slash_arc.png");
            if (!File.Exists(slashPath))
            {
                Texture2D slash = GenerateSlashArcTexture(256);
                File.WriteAllBytes(slashPath, slash.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(slash);
            }

            string flamePuffPath = Path.Combine(TexturesFolder, "fx_flame_puff.png");
            if (!File.Exists(flamePuffPath))
            {
                Texture2D puff = GenerateFlamePuffTexture(256);
                File.WriteAllBytes(flamePuffPath, puff.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(puff);
            }

            string dustRingPath = Path.Combine(TexturesFolder, "fx_dust_ring.png");
            if (!File.Exists(dustRingPath))
            {
                Texture2D dust = GenerateDustRingTexture(256);
                File.WriteAllBytes(dustRingPath, dust.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(dust);
            }

            string sparkNeedlePath = Path.Combine(TexturesFolder, "fx_spark_needle.png");
            if (!File.Exists(sparkNeedlePath))
            {
                Texture2D needle = GenerateSparkNeedleTexture(128, 256);
                File.WriteAllBytes(sparkNeedlePath, needle.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(needle);
            }

            AssetDatabase.Refresh();
        }

        private static Texture2D GenerateFlamePuffTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Atan2(dy, dx);

                    // Layered organic billowing noise for fiery smoke puffs
                    float n1 = Mathf.Sin(dx * 5.2f + dy * 3.1f) * 0.5f + 0.5f;
                    float n2 = Mathf.Cos(dx * 8.7f - dy * 7.4f + 1.3f) * 0.5f + 0.5f;
                    float n3 = Mathf.Sin(a * 5f + r * 7.5f) * 0.5f + 0.5f;
                    float n4 = Mathf.PerlinNoise(x * 0.045f + 11.7f, y * 0.045f + 4.3f);
                    float billow = n4 * 0.52f + n1 * 0.18f + n2 * 0.15f + n3 * 0.15f;

                    float mask = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f + billow * 0.36f, 0.94f, r));
                    float core = Mathf.Exp(-r * r * 5.2f);
                    float edge = Mathf.Clamp01(mask * (0.62f + 0.58f * billow));
                    float alpha = Mathf.Clamp01(Mathf.Max(core * 0.95f, edge));
                    float shade = Mathf.Clamp01(0.58f + core * 0.42f + (n4 - 0.5f) * 0.25f);
                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateDustRingTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Atan2(dy, dx);

                    float swirl = Mathf.PerlinNoise(Mathf.Cos(a) * 2.1f + r * 3.8f + 5f, Mathf.Sin(a) * 2.1f + r * 3.8f + 9f);
                    float wisps = Mathf.PerlinNoise(x * 0.055f + 2.4f, y * 0.055f + 8.1f);
                    float mainRing = Mathf.Exp(-Mathf.Pow((r - (0.66f + (swirl - 0.5f) * 0.14f)) / 0.16f, 2f));
                    float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.84f) / 0.07f, 2f)) * 0.45f;
                    float intensity = Mathf.Clamp01((mainRing * (0.65f + wisps * 0.55f) + outerRing * swirl));
                    intensity *= Mathf.Clamp01(1f - Mathf.SmoothStep(0.90f, 1.0f, r));
                    intensity *= Mathf.SmoothStep(0.18f, 0.45f, r);
                    pixels[y * size + x] = new Color(1f, 0.96f, 0.88f, intensity);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateSparkNeedleTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[width * height];
            float hw = (width - 1) * 0.5f;
            float hh = (height - 1) * 0.5f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = (x - hw) / hw;
                    float dy = (y - hh) / hh;

                    // Razor-sharp elongated diamond/needle spark with incandescent core
                    float coreX = Mathf.Exp(-dx * dx * 22f);
                    float glowX = Mathf.Exp(-dx * dx * 5.2f);
                    float lengthFalloff = Mathf.Clamp01(1f - Mathf.Abs(dy));
                    float tip = Mathf.Pow(lengthFalloff, 1.35f);

                    float core = coreX * Mathf.Pow(lengthFalloff, 0.9f);
                    float halo = glowX * tip * 0.72f;
                    float intensity = Mathf.Clamp01(core + halo);
                    float hot = Mathf.Clamp01(0.65f + core * 0.55f);
                    pixels[y * width + x] = new Color(1f, hot, Mathf.Clamp01(core * 0.95f), intensity);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateMandalaTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Atan2(dy, dx);

                    float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.86f) / 0.045f, 2f));
                    float midRing = Mathf.Exp(-Mathf.Pow((r - 0.64f) / 0.035f, 2f));
                    float innerRing = Mathf.Exp(-Mathf.Pow((r - 0.40f) / 0.032f, 2f));

                    // 8-petal lotus + 12 rune spokes between outer & mid rings
                    float spokes = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 6f)), 10f) *
                                   Mathf.SmoothStep(0.38f, 0.45f, r) * (1f - Mathf.SmoothStep(0.84f, 0.90f, r));
                    float diamond = Mathf.Exp(-Mathf.Pow((Mathf.Abs(dx) + Mathf.Abs(dy) - 0.72f) / 0.045f, 2f));
                    float squareRot = Mathf.Exp(-Mathf.Pow((Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) - 0.52f) / 0.04f, 2f));
                    float coreGlow = Mathf.Exp(-r * r * 14f) * 0.65f;

                    float intensity = Mathf.Clamp01(outerRing * 1.15f + midRing * 0.9f + innerRing * 0.95f +
                                                    spokes * 0.85f + diamond * 0.8f + squareRot * 0.75f + coreGlow);
                    intensity *= Mathf.Clamp01(1f - Mathf.SmoothStep(0.92f, 1.0f, r));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, intensity);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateSlashArcTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    // Sharp crescent spanning top/front (-115 deg to +115 deg, tapering at ends)
                    float arcEnvelope = Mathf.Clamp01(1f - Mathf.Abs(ang) / 2.15f);
                    float targetRadius = 0.74f;
                    float thickness = Mathf.Lerp(0.03f, 0.14f, arcEnvelope);
                    float radial = Mathf.Exp(-Mathf.Pow((r - targetRadius) / thickness, 2f));
                    float edgeStreak = Mathf.Exp(-Mathf.Pow((r - 0.82f) / 0.025f, 2f)) * 0.7f;
                    float intensity = Mathf.Clamp01((radial + edgeStreak) * Mathf.Pow(arcEnvelope, 0.65f));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, intensity);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static void GenerateAllEffekseerEffects()
        {
            BuildEffect("ArrowTrail", BuildArrowTrailEffect);
            BuildEffect("ArrowImpact", BuildArrowImpactEffect);
            BuildEffect("CombatHitSpark", BuildCombatHitSparkEffect);
            BuildEffect("CombatDefeatBurst", BuildCombatDefeatBurstEffect);
            BuildEffect("InteractableAura", BuildInteractableAuraEffect);
            BuildEffect("InteractableBurst", BuildInteractableBurstEffect);
            BuildEffect("MechanismActivation", BuildMechanismActivationEffect);
            BuildEffect("AstralChargeSigil", BuildAstralChargeSigilEffect);
            BuildEffect("DivineAstraImpact", BuildDivineAstraImpactEffect);
            BuildEffect("RakshasaInfernoSlam", BuildRakshasaInfernoSlamEffect);
            BuildEffect("BladeSlashArc", BuildBladeSlashArcEffect);
            BuildEffect("SuryaArrowExplosion", BuildSuryaArrowExplosionEffect);
            BuildEffect("FlameStreamBlast", BuildFlameStreamBlastEffect);
            BuildEffect("AstralWaveBlast", BuildAstralWaveBlastEffect);
            BuildEffect("DirectionalSparkShower", BuildDirectionalSparkShowerEffect);
            BuildEffect("HeavyGroundSlam", BuildHeavyGroundSlamEffect);
            BuildEffect("ParryClashFlash", BuildParryClashFlashEffect);
            BuildEffect("PerilDangerFlash", BuildPerilDangerFlashEffect);
        }

        private static void BuildEffect(string effectName, Action<string> configureNodes)
        {
            string relEfkPath = EffekseerFolder + "/" + effectName + ".efk";
            string relAssetPath = EffekseerFolder + "/" + effectName + ".asset";
            string fullEfkPath = Path.GetFullPath(relEfkPath);
            string staleEfkefc = EffekseerFolder + "/" + effectName + ".efkefc";
            if (File.Exists(staleEfkefc))
            {
                AssetDatabase.DeleteAsset(staleEfkefc);
            }

            Core.New();
            while (Core.Root.Children.Count > 0)
            {
                Core.Root.RemoveChild(Core.Root.Children[0]);
            }

            configureNodes(fullEfkPath);

            // Sets Core.FullPath cleanly so relative texture paths resolve identically for XML & SKFE binary export.
            System.Xml.XmlDocument editorXml = Core.SaveAsXmlDocument(fullEfkPath);

            Directory.CreateDirectory(SourcesBackupFolder);
            string xmlBackupPath = Path.Combine(SourcesBackupFolder, effectName + ".efkproj");
            editorXml.Save(xmlBackupPath);

            EffekseerTool.Binary.Exporter exporter = new EffekseerTool.Binary.Exporter();
            byte[] binaryData = exporter.Export(1.0f, EffekseerTool.Binary.ExporterVersion.Latest);
            if (binaryData == null || binaryData.Length < 8)
            {
                Debug.LogError("[Project Ayodhya] Failed to export Effekseer binary bytes for " + effectName);
                return;
            }

            File.WriteAllBytes(fullEfkPath, binaryData);
            AssetDatabase.ImportAsset(relEfkPath, ImportAssetOptions.ForceUpdate);

            if (AssetDatabase.LoadAssetAtPath<EffekseerEffectAsset>(relAssetPath) == null)
            {
                EffekseerEffectAsset.CreateAsset(relEfkPath, binaryData);
            }
        }

        private static void BuildArrowTrailEffect(string fullPath)
        {
            Core.IsLoop = true;
            Core.StartFrame = 0;
            Core.EndFrame = 60;

            // Core glowing aura locked onto the arrow shaft
            EffData.Node core = AddChildNode(Core.Root, "ArrowGlowCore",
                maxGen: 1, infinite: false, genTime: 1f, life: 40,
                locType: ParentEffectType.Already, rotType: ParentEffectType.Already, scaleType: ParentEffectType.Already);
            core.CommonValues.RemoveWhenLifeIsExtinct.Value = false;
            ConfigureSprite(core, TexSoftGlow, AlphaBlendType.Add,
                RendererValues.BillboardType.Billboard, fadeIn: 3f, fadeOut: 8f);
            SetSpriteColor(core, new Color32(255, 232, 145, 190), new Color32(255, 170, 55, 140));
            SetUniformScaleFixed(core, 0.36f);

            // Trailing golden wind sparks left behind in world space as the arrow flies
            EffData.Node trail = AddChildNode(Core.Root, "ArrowWindSparks",
                maxGen: 1, infinite: true, genTime: 1.0f, life: 16,
                locType: ParentEffectType.WhenCreating, rotType: ParentEffectType.WhenCreating, scaleType: ParentEffectType.WhenCreating);
            trail.GenerationLocationValues.Type.Value = GenerationLocationValues.ParameterType.Sphere;
            trail.GenerationLocationValues.Sphere.Radius.Center = 0.04f;
            trail.GenerationLocationValues.Sphere.Radius.Amplitude = 0.03f;

            trail.LocationValues.Type.Value = LocationValues.ParamaterType.PVA;
            SetVectorRandom(trail.LocationValues.PVA.Velocity, 0f, 0.008f, 0f, 0.014f, 0.014f, 0.014f);

            trail.RotationValues.Type.Value = RotationValues.ParamaterType.PVA;
            SetVectorRandom(trail.RotationValues.PVA.Rotation, 0f, 0f, 0f, 0f, 0f, 180f);
            SetVectorRandom(trail.RotationValues.PVA.Velocity, 0f, 0f, 4f, 0f, 0f, 4f);

            trail.ScalingValues.Type.Value = ScaleValues.ParamaterType.SingleEasing;
            trail.ScalingValues.SingleEasing.Start.Center = 0.24f;
            trail.ScalingValues.SingleEasing.Start.Amplitude = 0.06f;
            trail.ScalingValues.SingleEasing.End.Center = 0.02f;

            ConfigureSprite(trail, TexSparkStreak, AlphaBlendType.Add,
                RendererValues.BillboardType.RotatedBillboard, fadeIn: 1f, fadeOut: 10f);
            SetSpriteColor(trail, new Color32(255, 240, 175, 235), new Color32(255, 130, 32, 0));
        }

        private static void BuildArrowImpactEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 36;

            CreateFlashCoreNode(Core.Root, "ImpactFlash", life: 14, startScale: 0.35f, endScale: 1.45f,
                startColor: new Color32(255, 248, 210, 255), endColor: new Color32(255, 155, 45, 0));

            CreateRingNode(Core.Root, "ImpactRing", life: 18,
                billboard: RendererValues.BillboardType.Billboard, tiltX: 0f,
                startOuter: 0.20f, endOuter: 1.45f, startInner: 0.05f, endInner: 1.25f,
                startColor: new Color32(255, 225, 120, 235), endColor: new Color32(255, 135, 35, 0));

            CreateSparkBurstNode(Core.Root, "ImpactSparks", count: 20, life: 22, sphereRadius: 0.06f,
                speed: 0.16f, speedAmp: 0.09f, gravityY: -0.004f,
                startScale: 0.30f, endScale: 0.04f,
                startColor: new Color32(255, 240, 165, 255), endColor: new Color32(255, 115, 25, 0));
        }

        private static void BuildCombatHitSparkEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 42;

            CreateFlashCoreNode(Core.Root, "HitCoreFlash", life: 16, startScale: 0.45f, endScale: 2.0f,
                startColor: new Color32(255, 245, 220, 255), endColor: new Color32(255, 140, 40, 0));

            CreateRingNode(Core.Root, "HitShockwaveCam", life: 20,
                billboard: RendererValues.BillboardType.Billboard, tiltX: 0f,
                startOuter: 0.25f, endOuter: 2.15f, startInner: 0.08f, endInner: 1.90f,
                startColor: new Color32(255, 215, 110, 240), endColor: new Color32(255, 95, 25, 0));

            CreateRingNode(Core.Root, "HitShockwaveGround", life: 22,
                billboard: RendererValues.BillboardType.Fixed, tiltX: 90f,
                startOuter: 0.30f, endOuter: 2.35f, startInner: 0.12f, endInner: 2.10f,
                startColor: new Color32(255, 185, 75, 200), endColor: new Color32(255, 80, 20, 0));

            CreateSparkBurstNode(Core.Root, "HitSparks", count: 28, life: 26, sphereRadius: 0.14f,
                speed: 0.22f, speedAmp: 0.11f, gravityY: -0.005f,
                startScale: 0.38f, endScale: 0.05f,
                startColor: new Color32(255, 240, 180, 255), endColor: new Color32(255, 90, 20, 0));

            CreateRisingEmberNode(Core.Root, "HitEmbers", count: 14, infinite: false, genTime: 0.001f, life: 32,
                circleRadius: 0.28f, riseSpeed: 0.045f, sizeStart: 0.24f, sizeEnd: 0.05f,
                startColor: new Color32(255, 195, 85, 220), endColor: new Color32(220, 60, 18, 0));
        }

        private static void BuildCombatDefeatBurstEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 65;

            CreateFlashCoreNode(Core.Root, "DefeatFlash", life: 24, startScale: 0.65f, endScale: 3.4f,
                startColor: new Color32(255, 235, 175, 255), endColor: new Color32(255, 115, 30, 0));

            CreateRingNode(Core.Root, "DefeatRingFloor", life: 32,
                billboard: RendererValues.BillboardType.Fixed, tiltX: 90f,
                startOuter: 0.35f, endOuter: 3.8f, startInner: 0.10f, endInner: 3.4f,
                startColor: new Color32(255, 205, 95, 240), endColor: new Color32(235, 80, 20, 0));

            CreateRingNode(Core.Root, "DefeatRingVertical", life: 28,
                billboard: RendererValues.BillboardType.Billboard, tiltX: 0f,
                startOuter: 0.30f, endOuter: 3.1f, startInner: 0.10f, endInner: 2.8f,
                startColor: new Color32(255, 225, 145, 220), endColor: new Color32(255, 110, 35, 0));

            CreateSparkBurstNode(Core.Root, "DefeatSparks", count: 38, life: 34, sphereRadius: 0.25f,
                speed: 0.26f, speedAmp: 0.14f, gravityY: -0.004f,
                startScale: 0.45f, endScale: 0.05f,
                startColor: new Color32(255, 245, 195, 255), endColor: new Color32(255, 95, 25, 0));

            CreateRisingEmberNode(Core.Root, "DefeatAscendingEmbers", count: 24, infinite: false, genTime: 0.001f, life: 52,
                circleRadius: 0.55f, riseSpeed: 0.075f, sizeStart: 0.32f, sizeEnd: 0.06f,
                startColor: new Color32(255, 215, 105, 240), endColor: new Color32(240, 75, 20, 0));
        }

        private static void BuildInteractableAuraEffect(string fullPath)
        {
            Core.IsLoop = true;
            Core.StartFrame = 0;
            Core.EndFrame = 90;

            // Breathing golden core glow
            EffData.Node pulse = AddChildNode(Core.Root, "AuraGlowPulse",
                maxGen: 1, infinite: true, genTime: 40f, life: 55,
                locType: ParentEffectType.Already, rotType: ParentEffectType.Already, scaleType: ParentEffectType.Already);
            pulse.ScalingValues.Type.Value = ScaleValues.ParamaterType.SingleEasing;
            pulse.ScalingValues.SingleEasing.Start.Center = 0.75f;
            pulse.ScalingValues.SingleEasing.End.Center = 1.45f;
            ConfigureSprite(pulse, TexSoftGlow, AlphaBlendType.Add,
                RendererValues.BillboardType.Billboard, fadeIn: 16f, fadeOut: 22f);
            SetSpriteColor(pulse, new Color32(255, 220, 120, 140), new Color32(255, 185, 65, 0));

            // Sacred golden embers drifting upwards gently
            CreateRisingEmberNode(Core.Root, "AuraRisingPetals", count: 1, infinite: true, genTime: 6.5f, life: 60,
                circleRadius: 0.48f, riseSpeed: 0.028f, sizeStart: 0.22f, sizeEnd: 0.06f,
                startColor: new Color32(255, 232, 145, 215), endColor: new Color32(255, 165, 45, 0));
        }

        private static void BuildInteractableBurstEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 60;

            CreateFlashCoreNode(Core.Root, "ClueIlluminatedFlash", life: 24, startScale: 0.45f, endScale: 2.3f,
                startColor: new Color32(255, 246, 195, 255), endColor: new Color32(255, 180, 55, 0));

            CreateRingNode(Core.Root, "ClueSacredRing", life: 32,
                billboard: RendererValues.BillboardType.Fixed, tiltX: 90f,
                startOuter: 0.25f, endOuter: 2.4f, startInner: 0.08f, endInner: 2.15f,
                startColor: new Color32(255, 225, 115, 240), endColor: new Color32(255, 165, 40, 0));

            CreateRisingEmberNode(Core.Root, "ClueSacredPetals", count: 28, infinite: false, genTime: 0.001f, life: 48,
                circleRadius: 0.55f, riseSpeed: 0.07f, sizeStart: 0.28f, sizeEnd: 0.05f,
                startColor: new Color32(255, 242, 170, 255), endColor: new Color32(255, 155, 35, 0));
        }

        private static void BuildMechanismActivationEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 90;

            CreateFlashCoreNode(Core.Root, "SuryaCoreFlash", life: 30, startScale: 0.6f, endScale: 3.4f,
                startColor: new Color32(255, 248, 200, 255), endColor: new Color32(255, 175, 45, 0));

            // Celestial ascending Surya beam pillar
            EffData.Node beam = AddChildNode(Core.Root, "SuryaCelestialBeam",
                maxGen: 1, infinite: false, genTime: 1f, life: 75,
                locType: ParentEffectType.Already, rotType: ParentEffectType.Already, scaleType: ParentEffectType.Already);
            beam.LocationValues.Type.Value = LocationValues.ParamaterType.Fixed;
            beam.LocationValues.Fixed.Location.Y.Value = 3.2f;
            beam.ScalingValues.Type.Value = ScaleValues.ParamaterType.Easing;
            SetVectorRandom(beam.ScalingValues.Easing.Start, 0.4f, 0.8f, 0.4f, 0f, 0f, 0f);
            SetVectorRandom(beam.ScalingValues.Easing.End, 1.85f, 7.6f, 1.85f, 0f, 0f, 0f);
            ConfigureSprite(beam, TexBeamRay, AlphaBlendType.Add,
                RendererValues.BillboardType.YAxisFixed, fadeIn: 10f, fadeOut: 28f);
            SetSpriteColor(beam, new Color32(255, 232, 130, 235), new Color32(255, 165, 35, 0));

            CreateRingNode(Core.Root, "SuryaShockwaveGround", life: 42,
                billboard: RendererValues.BillboardType.Fixed, tiltX: 90f,
                startOuter: 0.3f, endOuter: 4.4f, startInner: 0.1f, endInner: 4.0f,
                startColor: new Color32(255, 235, 130, 245), endColor: new Color32(255, 145, 25, 0));

            CreateRingNode(Core.Root, "SuryaShockwaveAir", life: 32,
                billboard: RendererValues.BillboardType.Billboard, tiltX: 0f,
                startOuter: 0.25f, endOuter: 3.2f, startInner: 0.08f, endInner: 2.9f,
                startColor: new Color32(255, 245, 175, 225), endColor: new Color32(255, 160, 40, 0));

            CreateSparkBurstNode(Core.Root, "SuryaRadiantSparks", count: 42, life: 45, sphereRadius: 0.35f,
                speed: 0.22f, speedAmp: 0.12f, gravityY: 0.003f,
                startScale: 0.42f, endScale: 0.06f,
                startColor: new Color32(255, 245, 185, 255), endColor: new Color32(255, 165, 40, 0));
        }

        private static void BuildAstralChargeSigilEffect(string fullPath)
        {
            Core.IsLoop = true;
            Core.StartFrame = 0;
            Core.EndFrame = 60;

            // Spinning sacred cyan-gold mandala ring flat on the ground/air
            EffData.Node mandala = AddChildNode(Core.Root, "AstralMandalaRing",
                maxGen: 1, infinite: false, genTime: 1f, life: 60,
                locType: ParentEffectType.Already, rotType: ParentEffectType.Already, scaleType: ParentEffectType.Already);
            mandala.CommonValues.RemoveWhenLifeIsExtinct.Value = false;
            mandala.RotationValues.Type.Value = RotationValues.ParamaterType.PVA;
            SetVectorRandom(mandala.RotationValues.PVA.Rotation, 90f, 0f, 0f, 0f, 0f, 0f);
            SetVectorRandom(mandala.RotationValues.PVA.Velocity, 0f, 0f, 2.8f, 0f, 0f, 0f);
            mandala.ScalingValues.Type.Value = ScaleValues.ParamaterType.SingleEasing;
            mandala.ScalingValues.SingleEasing.Start.Center = 2.6f;
            mandala.ScalingValues.SingleEasing.End.Center = 3.1f;
            ConfigureSprite(mandala, TexArcaneMandala, AlphaBlendType.Add,
                RendererValues.BillboardType.Fixed, fadeIn: 6f, fadeOut: 8f);
            SetSpriteColor(mandala, new Color32(130, 225, 255, 235), new Color32(255, 205, 95, 210));

            // Swirling ascending lightning embers around the caster
            CreateRisingEmberNode(Core.Root, "AstralChargeSparks", count: 2, infinite: true, genTime: 2.5f, life: 36,
                circleRadius: 1.05f, riseSpeed: 0.085f, sizeStart: 0.34f, sizeEnd: 0.05f,
                startColor: new Color32(165, 240, 255, 255), endColor: new Color32(255, 195, 70, 0));
        }

        private static void BuildDivineAstraImpactEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 75;

            // Blinding central white-cyan flash bloom
            CreateFlashCoreNode(Core.Root, "AstraCoreBloom", life: 22, startScale: 0.9f, endScale: 5.2f,
                startColor: new Color32(235, 250, 255, 255), endColor: new Color32(95, 195, 255, 0));

            // Dramatic vertical & tilted astral light ray starbursts
            for (int i = 0; i < 6; i++)
            {
                float tiltZ = i * 30f;
                EffData.Node ray = AddChildNode(Core.Root, "AstraStarRay_" + i,
                    maxGen: 1, infinite: false, genTime: 0.001f, life: 26);
                ray.RotationValues.Type.Value = RotationValues.ParamaterType.Fixed;
                ray.RotationValues.Fixed.Rotation.Z.Value = tiltZ;
                ray.ScalingValues.Type.Value = ScaleValues.ParamaterType.Easing;
                SetVectorRandom(ray.ScalingValues.Easing.Start, 0.25f, 1.2f, 0.25f, 0f, 0f, 0f);
                SetVectorRandom(ray.ScalingValues.Easing.End, 0.55f, 6.2f, 0.55f, 0f, 0f, 0f);
                ConfigureSprite(ray, TexBeamRay, AlphaBlendType.Add,
                    RendererValues.BillboardType.YAxisFixed, fadeIn: 1f, fadeOut: 14f);
                SetSpriteColor(ray, new Color32(205, 245, 255, 255), new Color32(115, 190, 255, 0));
            }

            CreateRingNode(Core.Root, "AstraGroundShockwave", life: 36,
                billboard: RendererValues.BillboardType.Fixed, tiltX: 90f,
                startOuter: 0.45f, endOuter: 5.8f, startInner: 0.15f, endInner: 5.2f,
                startColor: new Color32(170, 238, 255, 255), endColor: new Color32(255, 185, 60, 0));

            CreateRingNode(Core.Root, "AstraCamShockwave", life: 28,
                billboard: RendererValues.BillboardType.Billboard, tiltX: 0f,
                startOuter: 0.35f, endOuter: 4.5f, startInner: 0.10f, endInner: 4.0f,
                startColor: new Color32(255, 248, 220, 255), endColor: new Color32(95, 185, 255, 0));

            CreateSparkBurstNode(Core.Root, "AstraLightningSparks", count: 52, life: 42, sphereRadius: 0.30f,
                speed: 0.34f, speedAmp: 0.16f, gravityY: -0.004f,
                startScale: 0.56f, endScale: 0.06f,
                startColor: new Color32(220, 248, 255, 255), endColor: new Color32(255, 165, 45, 0));
        }

        private static void BuildRakshasaInfernoSlamEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 60;

            CreateFlashCoreNode(Core.Root, "InfernoCoreFlash", life: 20, startScale: 0.65f, endScale: 3.2f,
                startColor: new Color32(255, 175, 70, 255), endColor: new Color32(215, 30, 12, 0));

            CreateRingNode(Core.Root, "InfernoGroundWave", life: 32,
                billboard: RendererValues.BillboardType.Fixed, tiltX: 90f,
                startOuter: 0.35f, endOuter: 4.2f, startInner: 0.12f, endInner: 3.6f,
                startColor: new Color32(255, 135, 35, 250), endColor: new Color32(185, 18, 12, 0));

            CreateSparkBurstNode(Core.Root, "InfernoBurstSparks", count: 38, life: 34, sphereRadius: 0.25f,
                speed: 0.25f, speedAmp: 0.12f, gravityY: -0.003f,
                startScale: 0.44f, endScale: 0.05f,
                startColor: new Color32(255, 185, 65, 255), endColor: new Color32(195, 25, 15, 0));

            CreateRisingEmberNode(Core.Root, "InfernoFlamePlume", count: 24, infinite: false, genTime: 0.001f, life: 42,
                circleRadius: 1.25f, riseSpeed: 0.095f, sizeStart: 0.42f, sizeEnd: 0.08f,
                startColor: new Color32(255, 140, 38, 245), endColor: new Color32(150, 15, 8, 0));
        }

        private static void BuildBladeSlashArcEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 28;

            EffData.Node arc = AddChildNode(Core.Root, "SlashCrescent", maxGen: 1, infinite: false, genTime: 0.001f, life: 18);
            arc.RotationValues.Type.Value = RotationValues.ParamaterType.PVA;
            SetVectorRandom(arc.RotationValues.PVA.Rotation, 90f, 0f, -55f, 0f, 0f, 0f);
            SetVectorRandom(arc.RotationValues.PVA.Velocity, 0f, 0f, 11f, 0f, 0f, 0f);
            arc.ScalingValues.Type.Value = ScaleValues.ParamaterType.SingleEasing;
            arc.ScalingValues.SingleEasing.Start.Center = 2.0f;
            arc.ScalingValues.SingleEasing.End.Center = 3.2f;
            ConfigureSprite(arc, TexSlashArc, AlphaBlendType.Add,
                RendererValues.BillboardType.Fixed, fadeIn: 1f, fadeOut: 10f);
            SetSpriteColor(arc, new Color32(255, 195, 95, 255), new Color32(255, 45, 18, 0));

            CreateSparkBurstNode(Core.Root, "SlashTrailSparks", count: 16, life: 18, sphereRadius: 0.35f,
                speed: 0.16f, speedAmp: 0.08f, gravityY: -0.003f,
                startScale: 0.28f, endScale: 0.04f,
                startColor: new Color32(255, 180, 65, 255), endColor: new Color32(215, 35, 15, 0));
        }

        private static void BuildSuryaArrowExplosionEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 85;

            // Radiant golden-emerald solar flash bloom
            CreateFlashCoreNode(Core.Root, "SuryaSolarFlash", life: 26, startScale: 1.0f, endScale: 5.8f,
                startColor: new Color32(235, 255, 195, 255), endColor: new Color32(65, 235, 130, 0));

            // Spinning sacred ground Mandala imprint on impact
            EffData.Node mandala = AddChildNode(Core.Root, "SuryaGroundMandala", maxGen: 1, infinite: false, genTime: 0.001f, life: 52);
            mandala.RotationValues.Type.Value = RotationValues.ParamaterType.PVA;
            SetVectorRandom(mandala.RotationValues.PVA.Rotation, 90f, 0f, 0f, 0f, 0f, 0f);
            SetVectorRandom(mandala.RotationValues.PVA.Velocity, 0f, 0f, 4.2f, 0f, 0f, 0f);
            mandala.ScalingValues.Type.Value = ScaleValues.ParamaterType.SingleEasing;
            mandala.ScalingValues.SingleEasing.Start.Center = 1.6f;
            mandala.ScalingValues.SingleEasing.End.Center = 5.4f;
            ConfigureSprite(mandala, TexSuryaGroundMandala, AlphaBlendType.Add,
                RendererValues.BillboardType.Fixed, fadeIn: 2f, fadeOut: 22f);
            SetSpriteColor(mandala, new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 0));

            // Ascending golden-emerald solar pillar
            EffData.Node pillar = AddChildNode(Core.Root, "SuryaVortexPillar", maxGen: 1, infinite: false, genTime: 0.001f, life: 48);
            pillar.LocationValues.Type.Value = LocationValues.ParamaterType.Fixed;
            pillar.LocationValues.Fixed.Location.Y.Value = 3.6f;
            pillar.ScalingValues.Type.Value = ScaleValues.ParamaterType.Easing;
            SetVectorRandom(pillar.ScalingValues.Easing.Start, 0.55f, 1.4f, 0.55f, 0f, 0f, 0f);
            SetVectorRandom(pillar.ScalingValues.Easing.End, 2.4f, 9.2f, 2.4f, 0f, 0f, 0f);
            ConfigureSprite(pillar, TexBeamRay, AlphaBlendType.Add,
                RendererValues.BillboardType.YAxisFixed, fadeIn: 2f, fadeOut: 22f);
            SetSpriteColor(pillar, new Color32(255, 236, 115, 245), new Color32(55, 225, 130, 0));

            CreateRingNode(Core.Root, "SuryaOuterShockwave", life: 38,
                billboard: RendererValues.BillboardType.Fixed, tiltX: 90f,
                startOuter: 0.4f, endOuter: 6.4f, startInner: 0.12f, endInner: 5.7f,
                startColor: new Color32(130, 255, 165, 255), endColor: new Color32(255, 190, 45, 0));

            CreateSparkBurstNode(Core.Root, "SuryaSolarSparks", count: 56, life: 44, sphereRadius: 0.35f,
                speed: 0.32f, speedAmp: 0.16f, gravityY: -0.003f,
                startScale: 0.54f, endScale: 0.05f,
                startColor: new Color32(245, 255, 145, 255), endColor: new Color32(45, 215, 125, 0));

            CreateRisingEmberNode(Core.Root, "SuryaLotusPetals", count: 30, infinite: false, genTime: 0.001f, life: 56,
                circleRadius: 1.55f, riseSpeed: 0.11f, sizeStart: 0.40f, sizeEnd: 0.06f,
                startColor: new Color32(255, 235, 110, 255), endColor: new Color32(55, 230, 140, 0));
        }

        private static void BuildFlameStreamBlastEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 64;

            CreateFlashCoreNode(Core.Root, "FlameBlastCore", life: 16, startScale: 0.7f, endScale: 3.4f,
                startColor: new Color32(255, 245, 175, 255), endColor: new Color32(255, 95, 20, 0));

            // Thick billowing orange-to-crimson volumetric flame puffs
            CreateVolumetricPuffBurstNode(Core.Root, "FlameBillowsHot", count: 22, life: 36, sphereRadius: 0.35f,
                speed: 0.16f, speedAmp: 0.11f, riseY: 0.055f, startScale: 0.85f, endScale: 2.35f,
                startColor: new Color32(255, 215, 78, 235), endColor: new Color32(225, 42, 12, 0),
                blend: AlphaBlendType.Add);

            CreateVolumetricPuffBurstNode(Core.Root, "FlameBillowsSmoke", count: 14, life: 48, sphereRadius: 0.48f,
                speed: 0.11f, speedAmp: 0.07f, riseY: 0.075f, startScale: 1.1f, endScale: 2.95f,
                startColor: new Color32(215, 75, 22, 185), endColor: new Color32(38, 16, 12, 0),
                blend: AlphaBlendType.Blend);

            CreateNeedleSparkNode(Core.Root, "FlameEmberNeedles", count: 32, life: 32, sphereRadius: 0.25f,
                speed: 0.30f, speedAmp: 0.14f, gravityY: -0.005f, scaleX: 0.22f, scaleY: 1.45f,
                startColor: new Color32(255, 242, 160, 255), endColor: new Color32(255, 85, 18, 0));
        }

        private static void BuildAstralWaveBlastEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 60;

            CreateFlashCoreNode(Core.Root, "AstralWaveCore", life: 18, startScale: 0.8f, endScale: 4.6f,
                startColor: new Color32(235, 252, 255, 255), endColor: new Color32(45, 165, 255, 0));

            CreateVolumetricPuffBurstNode(Core.Root, "AstralMistBillows", count: 18, life: 34, sphereRadius: 0.42f,
                speed: 0.20f, speedAmp: 0.10f, riseY: 0.03f, startScale: 0.90f, endScale: 2.45f,
                startColor: new Color32(125, 232, 255, 215), endColor: new Color32(35, 105, 255, 0),
                blend: AlphaBlendType.Add);

            CreateRingNode(Core.Root, "AstralWaveGround", life: 32,
                billboard: RendererValues.BillboardType.Fixed, tiltX: 90f,
                startOuter: 0.4f, endOuter: 5.2f, startInner: 0.15f, endInner: 4.5f,
                startColor: new Color32(165, 245, 255, 250), endColor: new Color32(60, 155, 255, 0));

            CreateNeedleSparkNode(Core.Root, "AstralElectricNeedles", count: 44, life: 34, sphereRadius: 0.28f,
                speed: 0.38f, speedAmp: 0.18f, gravityY: -0.002f, scaleX: 0.18f, scaleY: 1.95f,
                startColor: new Color32(235, 252, 255, 255), endColor: new Color32(55, 165, 255, 0));
        }

        private static void BuildDirectionalSparkShowerEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 46;

            CreateFlashCoreNode(Core.Root, "SparkShowerFlash", life: 10, startScale: 0.45f, endScale: 2.1f,
                startColor: new Color32(255, 252, 225, 255), endColor: new Color32(255, 165, 45, 0));

            CreateNeedleSparkNode(Core.Root, "GoldenSparkNeedlesLong", count: 48, life: 34, sphereRadius: 0.12f,
                speed: 0.42f, speedAmp: 0.22f, gravityY: -0.008f, scaleX: 0.16f, scaleY: 2.35f,
                startColor: new Color32(255, 248, 200, 255), endColor: new Color32(255, 110, 22, 0));

            CreateNeedleSparkNode(Core.Root, "AmberSparkNeedlesFine", count: 28, life: 28, sphereRadius: 0.08f,
                speed: 0.28f, speedAmp: 0.16f, gravityY: -0.006f, scaleX: 0.11f, scaleY: 1.55f,
                startColor: new Color32(255, 220, 115, 255), endColor: new Color32(235, 72, 15, 0));
        }

        private static void BuildHeavyGroundSlamEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 72;

            CreateFlashCoreNode(Core.Root, "SlamImpactFlash", life: 16, startScale: 0.9f, endScale: 4.4f,
                startColor: new Color32(255, 238, 170, 255), endColor: new Color32(255, 95, 22, 0));

            // Expanding ground dust ring
            EffData.Node dustRing = AddChildNode(Core.Root, "SlamDustRing", maxGen: 1, infinite: false, genTime: 0.001f, life: 44);
            dustRing.RotationValues.Type.Value = RotationValues.ParamaterType.Fixed;
            dustRing.RotationValues.Fixed.Rotation.X.Value = 90f;
            dustRing.ScalingValues.Type.Value = ScaleValues.ParamaterType.SingleEasing;
            dustRing.ScalingValues.SingleEasing.Start.Center = 1.4f;
            dustRing.ScalingValues.SingleEasing.End.Center = 6.8f;
            ConfigureSprite(dustRing, TexDustRing, AlphaBlendType.Blend,
                RendererValues.BillboardType.Fixed, fadeIn: 2f, fadeOut: 24f);
            SetSpriteColor(dustRing, new Color32(228, 200, 162, 225), new Color32(145, 112, 82, 0));

            CreateRingNode(Core.Root, "SlamEnergyRing", life: 28,
                billboard: RendererValues.BillboardType.Fixed, tiltX: 90f,
                startOuter: 0.45f, endOuter: 5.8f, startInner: 0.14f, endInner: 5.1f,
                startColor: new Color32(255, 195, 78, 255), endColor: new Color32(215, 42, 12, 0));

            CreateVolumetricPuffBurstNode(Core.Root, "SlamDustPlumes", count: 22, life: 48, sphereRadius: 1.05f,
                speed: 0.15f, speedAmp: 0.09f, riseY: 0.085f, startScale: 1.15f, endScale: 2.9f,
                startColor: new Color32(222, 182, 134, 195), endColor: new Color32(95, 68, 48, 0),
                blend: AlphaBlendType.Blend);

            CreateVolumetricPuffBurstNode(Core.Root, "SlamFireBillows", count: 16, life: 34, sphereRadius: 0.55f,
                speed: 0.19f, speedAmp: 0.12f, riseY: 0.095f, startScale: 0.85f, endScale: 2.15f,
                startColor: new Color32(255, 188, 65, 240), endColor: new Color32(215, 36, 12, 0),
                blend: AlphaBlendType.Add);

            CreateNeedleSparkNode(Core.Root, "SlamGoldenNeedles", count: 52, life: 38, sphereRadius: 0.35f,
                speed: 0.40f, speedAmp: 0.20f, gravityY: -0.008f, scaleX: 0.18f, scaleY: 2.25f,
                startColor: new Color32(255, 245, 190, 255), endColor: new Color32(255, 92, 18, 0));
        }

        private static void BuildParryClashFlashEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 48;

            CreateFlashCoreNode(Core.Root, "ClashCoreWhite", life: 12, startScale: 0.75f, endScale: 3.8f,
                startColor: new Color32(255, 255, 245, 255), endColor: new Color32(255, 215, 95, 0));

            // Horizontal blinding clash flare
            EffData.Node flare = AddChildNode(Core.Root, "ClashLensFlare", maxGen: 1, infinite: false, genTime: 0.001f, life: 16);
            flare.RotationValues.Type.Value = RotationValues.ParamaterType.Fixed;
            flare.RotationValues.Fixed.Rotation.Z.Value = 90f;
            flare.ScalingValues.Type.Value = ScaleValues.ParamaterType.Easing;
            SetVectorRandom(flare.ScalingValues.Easing.Start, 0.35f, 1.8f, 0.35f, 0f, 0f, 0f);
            SetVectorRandom(flare.ScalingValues.Easing.End, 0.12f, 7.6f, 0.12f, 0f, 0f, 0f);
            ConfigureSprite(flare, TexBeamRay, AlphaBlendType.Add,
                RendererValues.BillboardType.Billboard, fadeIn: 1f, fadeOut: 9f);
            SetSpriteColor(flare, new Color32(255, 252, 220, 255), new Color32(255, 175, 55, 0));

            CreateRingNode(Core.Root, "ClashRingTight", life: 22,
                billboard: RendererValues.BillboardType.Billboard, tiltX: 0f,
                startOuter: 0.3f, endOuter: 3.9f, startInner: 0.1f, endInner: 3.5f,
                startColor: new Color32(255, 248, 200, 255), endColor: new Color32(255, 165, 35, 0));

            CreateNeedleSparkNode(Core.Root, "ClashSparkBurst", count: 56, life: 36, sphereRadius: 0.15f,
                speed: 0.45f, speedAmp: 0.22f, gravityY: -0.007f, scaleX: 0.17f, scaleY: 2.55f,
                startColor: new Color32(255, 250, 210, 255), endColor: new Color32(255, 125, 25, 0));
        }

        private static void BuildPerilDangerFlashEffect(string fullPath)
        {
            Core.IsLoop = false;
            Core.StartFrame = 0;
            Core.EndFrame = 36;

            CreateFlashCoreNode(Core.Root, "PerilRedCore", life: 16, startScale: 0.5f, endScale: 2.6f,
                startColor: new Color32(255, 220, 200, 255), endColor: new Color32(255, 20, 20, 0));

            // Razor-sharp horizontal crimson eye/weapon glint
            EffData.Node glint = AddChildNode(Core.Root, "PerilGlintStreak", maxGen: 1, infinite: false, genTime: 0.001f, life: 22);
            glint.RotationValues.Type.Value = RotationValues.ParamaterType.Fixed;
            glint.RotationValues.Fixed.Rotation.Z.Value = 90f;
            glint.ScalingValues.Type.Value = ScaleValues.ParamaterType.Easing;
            SetVectorRandom(glint.ScalingValues.Easing.Start, 0.22f, 0.9f, 0.22f, 0f, 0f, 0f);
            SetVectorRandom(glint.ScalingValues.Easing.End, 0.08f, 6.2f, 0.08f, 0f, 0f, 0f);
            ConfigureSprite(glint, TexBeamRay, AlphaBlendType.Add,
                RendererValues.BillboardType.Billboard, fadeIn: 1f, fadeOut: 12f);
            SetSpriteColor(glint, new Color32(255, 48, 36, 255), new Color32(205, 8, 8, 0));

            CreateRingNode(Core.Root, "PerilWarningRing", life: 24,
                billboard: RendererValues.BillboardType.Billboard, tiltX: 0f,
                startOuter: 0.25f, endOuter: 3.1f, startInner: 0.08f, endInner: 2.7f,
                startColor: new Color32(255, 58, 32, 245), endColor: new Color32(185, 8, 8, 0));
        }

        private static void CreateVolumetricPuffBurstNode(
            EffData.NodeBase parent,
            string name,
            int count,
            int life,
            float sphereRadius,
            float speed,
            float speedAmp,
            float riseY,
            float startScale,
            float endScale,
            Color32 startColor,
            Color32 endColor,
            AlphaBlendType blend)
        {
            EffData.Node node = AddChildNode(parent, name, maxGen: count, infinite: false, genTime: 0.001f, life: life);
            node.CommonValues.Life.Amplitude = Mathf.Max(3, life / 4);

            node.GenerationLocationValues.Type.Value = GenerationLocationValues.ParameterType.Sphere;
            node.GenerationLocationValues.Sphere.Radius.Center = sphereRadius;
            node.GenerationLocationValues.Sphere.Radius.Amplitude = sphereRadius * 0.45f;

            node.LocationValues.Type.Value = LocationValues.ParamaterType.PVA;
            node.LocationValues.PVA.Velocity.X.Amplitude = speed + speedAmp;
            node.LocationValues.PVA.Velocity.Y.Center = riseY;
            node.LocationValues.PVA.Velocity.Y.Amplitude = speed * 0.65f + speedAmp * 0.5f;
            node.LocationValues.PVA.Velocity.Z.Amplitude = speed + speedAmp;
            node.LocationValues.PVA.Acceleration.Y.Center = 0.0015f;

            node.RotationValues.Type.Value = RotationValues.ParamaterType.PVA;
            SetVectorRandom(node.RotationValues.PVA.Rotation, 0f, 0f, 0f, 0f, 0f, 180f);
            SetVectorRandom(node.RotationValues.PVA.Velocity, 0f, 0f, 0f, 0f, 0f, 2.2f);

            node.ScalingValues.Type.Value = ScaleValues.ParamaterType.SingleEasing;
            node.ScalingValues.SingleEasing.Start.Center = startScale;
            node.ScalingValues.SingleEasing.Start.Amplitude = startScale * 0.25f;
            node.ScalingValues.SingleEasing.End.Center = endScale;
            node.ScalingValues.SingleEasing.End.Amplitude = endScale * 0.2f;

            ConfigureSprite(node, TexFlamePuff, blend,
                RendererValues.BillboardType.Billboard, fadeIn: 2f, fadeOut: Mathf.Max(8f, life * 0.55f));
            SetSpriteColor(node, startColor, endColor);
        }

        private static void CreateNeedleSparkNode(
            EffData.NodeBase parent,
            string name,
            int count,
            int life,
            float sphereRadius,
            float speed,
            float speedAmp,
            float gravityY,
            float scaleX,
            float scaleY,
            Color32 startColor,
            Color32 endColor)
        {
            EffData.Node node = AddChildNode(parent, name, maxGen: count, infinite: false, genTime: 0.001f, life: life);
            node.CommonValues.Life.Amplitude = Mathf.Max(2, life / 4);

            node.GenerationLocationValues.EffectsRotation.Value = true;
            node.GenerationLocationValues.Type.Value = GenerationLocationValues.ParameterType.Sphere;
            node.GenerationLocationValues.Sphere.Radius.Center = sphereRadius;
            node.GenerationLocationValues.Sphere.RotationX.Center = 0f;
            node.GenerationLocationValues.Sphere.RotationX.Amplitude = 180f;
            node.GenerationLocationValues.Sphere.RotationY.Center = 0f;
            node.GenerationLocationValues.Sphere.RotationY.Amplitude = 180f;

            node.LocationValues.Type.Value = LocationValues.ParamaterType.PVA;
            node.LocationValues.PVA.Velocity.Y.Center = speed;
            node.LocationValues.PVA.Velocity.Y.Amplitude = speedAmp;
            node.LocationValues.PVA.Acceleration.Y.Center = -0.0045f;

            if (Mathf.Abs(gravityY) > 0.0001f)
            {
                node.LocationAbsValues.Type.Value = LocationAbsValues.ParamaterType.Gravity;
                node.LocationAbsValues.Gravity.Gravity.Y.Value = gravityY;
            }

            node.ScalingValues.Type.Value = ScaleValues.ParamaterType.Easing;
            SetVectorRandom(node.ScalingValues.Easing.Start, scaleX, scaleY, scaleX, scaleX * 0.2f, scaleY * 0.25f, 0f);
            SetVectorRandom(node.ScalingValues.Easing.End, scaleX * 0.25f, scaleY * 0.15f, scaleX * 0.25f, 0f, 0f, 0f);

            ConfigureSprite(node, TexSparkNeedle, AlphaBlendType.Add,
                RendererValues.BillboardType.RotatedBillboard, fadeIn: 1f, fadeOut: Mathf.Max(5f, life * 0.48f));
            SetSpriteColor(node, startColor, endColor);
        }

        // ---- Shared Node Builder Helpers ----

        private static EffData.Node AddChildNode(
            EffData.NodeBase parent,
            string nodeName,
            int maxGen,
            bool infinite,
            float genTime,
            int life,
            ParentEffectType locType = ParentEffectType.Already,
            ParentEffectType rotType = ParentEffectType.Already,
            ParentEffectType scaleType = ParentEffectType.Already)
        {
            EffData.Node node = parent.AddChild();
            node.Name.Value = nodeName;
            node.CommonValues.MaxGeneration.Value.Value = maxGen;
            node.CommonValues.MaxGeneration.Infinite.Value = infinite;
            node.CommonValues.GenerationTime.Center = genTime;
            node.CommonValues.Life.Center = life;
            node.CommonValues.Life.Amplitude = 0;
            node.CommonValues.LocationEffectType.Value = locType;
            node.CommonValues.RotationEffectType.Value = rotType;
            node.CommonValues.ScaleEffectType.Value = scaleType;
            node.CommonValues.RemoveWhenLifeIsExtinct.Value = true;
            return node;
        }

        private static void CreateFlashCoreNode(
            EffData.NodeBase parent, string name, int life, float startScale, float endScale, Color32 startColor, Color32 endColor)
        {
            EffData.Node node = AddChildNode(parent, name, maxGen: 1, infinite: false, genTime: 0.001f, life: life);
            node.ScalingValues.Type.Value = ScaleValues.ParamaterType.SingleEasing;
            node.ScalingValues.SingleEasing.Start.Center = startScale;
            node.ScalingValues.SingleEasing.End.Center = endScale;
            ConfigureSprite(node, TexSoftGlow, AlphaBlendType.Add,
                RendererValues.BillboardType.Billboard, fadeIn: 1f, fadeOut: Mathf.Max(4f, life * 0.65f));
            SetSpriteColor(node, startColor, endColor);
        }

        private static void CreateRingNode(
            EffData.NodeBase parent,
            string name,
            int life,
            RendererValues.BillboardType billboard,
            float tiltX,
            float startOuter,
            float endOuter,
            float startInner,
            float endInner,
            Color32 startColor,
            Color32 endColor)
        {
            EffData.Node node = AddChildNode(parent, name, maxGen: 1, infinite: false, genTime: 0.001f, life: life);
            if (Mathf.Abs(tiltX) > 0.01f)
            {
                node.RotationValues.Type.Value = RotationValues.ParamaterType.Fixed;
                node.RotationValues.Fixed.Rotation.X.Value = tiltX;
            }

            node.RendererCommonValues.Material.Value = RendererCommonValues.MaterialType.Default;
            node.RendererCommonValues.ColorTexture.SetAbsolutePath(Path.GetFullPath(EffekseerFolder + "/" + TexShockwaveRing));
            node.RendererCommonValues.AlphaBlend.Value = AlphaBlendType.Add;
            node.RendererCommonValues.ZWrite.Value = false;
            node.RendererCommonValues.ZTest.Value = true;
            node.RendererCommonValues.FadeInType.Value = RendererCommonValues.FadeType.Use;
            node.RendererCommonValues.FadeIn.Frame.Value = 2f;
            node.RendererCommonValues.FadeOutType.Value = RendererCommonValues.FadeType.Use;
            node.RendererCommonValues.FadeOut.Frame.Value = Mathf.Max(4f, life * 0.55f);

            node.DrawingValues.Type.Value = RendererValues.ParamaterType.Ring;
            RendererValues.RingParamater ring = node.DrawingValues.Ring;
            ring.Billboard.Value = billboard;
            ring.VertexCount.Value = 32;

            ring.Outer.Value = RendererValues.RingParamater.LocationType.Easing;
            ring.Outer_Easing.Start.X.Center = startOuter;
            ring.Outer_Easing.End.X.Center = endOuter;

            ring.Inner.Value = RendererValues.RingParamater.LocationType.Easing;
            ring.Inner_Easing.Start.X.Center = startInner;
            ring.Inner_Easing.End.X.Center = endInner;

            ring.OuterColor.Value = RendererValues.RingParamater.ColorType.Easing;
            SetColorEasing(ring.OuterColor_Easing, startColor, endColor);
            ring.CenterColor.Value = RendererValues.RingParamater.ColorType.Easing;
            SetColorEasing(ring.CenterColor_Easing, startColor, endColor);
            ring.InnerColor.Value = RendererValues.RingParamater.ColorType.Easing;
            SetColorEasing(ring.InnerColor_Easing, startColor, endColor);
        }

        private static void CreateSparkBurstNode(
            EffData.NodeBase parent,
            string name,
            int count,
            int life,
            float sphereRadius,
            float speed,
            float speedAmp,
            float gravityY,
            float startScale,
            float endScale,
            Color32 startColor,
            Color32 endColor)
        {
            EffData.Node node = AddChildNode(parent, name, maxGen: count, infinite: false, genTime: 0.001f, life: life);
            node.CommonValues.Life.Amplitude = Mathf.Max(2, life / 4);

            node.GenerationLocationValues.EffectsRotation.Value = true;
            node.GenerationLocationValues.Type.Value = GenerationLocationValues.ParameterType.Sphere;
            node.GenerationLocationValues.Sphere.Radius.Center = sphereRadius;
            node.GenerationLocationValues.Sphere.RotationX.Center = 0f;
            node.GenerationLocationValues.Sphere.RotationX.Amplitude = 180f;
            node.GenerationLocationValues.Sphere.RotationY.Center = 0f;
            node.GenerationLocationValues.Sphere.RotationY.Amplitude = 180f;

            node.LocationValues.Type.Value = LocationValues.ParamaterType.PVA;
            node.LocationValues.PVA.Velocity.Y.Center = speed;
            node.LocationValues.PVA.Velocity.Y.Amplitude = speedAmp;
            node.LocationValues.PVA.Acceleration.Y.Center = -0.0025f;

            if (Mathf.Abs(gravityY) > 0.0001f)
            {
                node.LocationAbsValues.Type.Value = LocationAbsValues.ParamaterType.Gravity;
                node.LocationAbsValues.Gravity.Gravity.Y.Value = gravityY;
            }

            node.ScalingValues.Type.Value = ScaleValues.ParamaterType.SingleEasing;
            node.ScalingValues.SingleEasing.Start.Center = startScale;
            node.ScalingValues.SingleEasing.Start.Amplitude = startScale * 0.25f;
            node.ScalingValues.SingleEasing.End.Center = endScale;

            ConfigureSprite(node, TexSparkStreak, AlphaBlendType.Add,
                RendererValues.BillboardType.RotatedBillboard, fadeIn: 1f, fadeOut: Mathf.Max(5f, life * 0.45f));
            SetSpriteColor(node, startColor, endColor);
        }

        private static void CreateRisingEmberNode(
            EffData.NodeBase parent,
            string name,
            int count,
            bool infinite,
            float genTime,
            int life,
            float circleRadius,
            float riseSpeed,
            float sizeStart,
            float sizeEnd,
            Color32 startColor,
            Color32 endColor)
        {
            EffData.Node node = AddChildNode(parent, name, maxGen: count, infinite: infinite, genTime: genTime, life: life);
            node.CommonValues.Life.Amplitude = Mathf.Max(4, life / 5);

            node.GenerationLocationValues.Type.Value = GenerationLocationValues.ParameterType.Circle;
            node.GenerationLocationValues.Circle.AxisDirection.Value = EffData.AxisType.YAxis;
            node.GenerationLocationValues.Circle.Radius.Center = circleRadius;
            node.GenerationLocationValues.Circle.Radius.Amplitude = circleRadius * 0.35f;

            node.LocationValues.Type.Value = LocationValues.ParamaterType.PVA;
            node.LocationValues.PVA.Velocity.X.Amplitude = riseSpeed * 0.45f;
            node.LocationValues.PVA.Velocity.Y.Center = riseSpeed;
            node.LocationValues.PVA.Velocity.Y.Amplitude = riseSpeed * 0.35f;
            node.LocationValues.PVA.Velocity.Z.Amplitude = riseSpeed * 0.45f;

            node.ScalingValues.Type.Value = ScaleValues.ParamaterType.SingleEasing;
            node.ScalingValues.SingleEasing.Start.Center = sizeStart;
            node.ScalingValues.SingleEasing.Start.Amplitude = sizeStart * 0.2f;
            node.ScalingValues.SingleEasing.End.Center = sizeEnd;

            ConfigureSprite(node, TexEmberPetal, AlphaBlendType.Add,
                RendererValues.BillboardType.Billboard, fadeIn: 8f, fadeOut: Mathf.Max(8f, life * 0.4f));
            SetSpriteColor(node, startColor, endColor);
        }

        private static void ConfigureSprite(
            EffData.Node node,
            string textureRelPath,
            AlphaBlendType blend,
            RendererValues.BillboardType billboard,
            float fadeIn,
            float fadeOut)
        {
            node.RendererCommonValues.Material.Value = RendererCommonValues.MaterialType.Default;
            node.RendererCommonValues.ColorTexture.SetAbsolutePath(Path.GetFullPath(EffekseerFolder + "/" + textureRelPath));
            node.RendererCommonValues.AlphaBlend.Value = blend;
            node.RendererCommonValues.ZWrite.Value = false;
            node.RendererCommonValues.ZTest.Value = true;

            if (fadeIn > 0f)
            {
                node.RendererCommonValues.FadeInType.Value = RendererCommonValues.FadeType.Use;
                node.RendererCommonValues.FadeIn.Frame.Value = fadeIn;
            }
            if (fadeOut > 0f)
            {
                node.RendererCommonValues.FadeOutType.Value = RendererCommonValues.FadeType.Use;
                node.RendererCommonValues.FadeOut.Frame.Value = fadeOut;
            }

            node.DrawingValues.Type.Value = RendererValues.ParamaterType.Sprite;
            node.DrawingValues.Sprite.Billboard.Value = billboard;
        }

        private static void SetSpriteColor(EffData.Node node, Color32 start, Color32 end)
        {
            node.DrawingValues.Sprite.ColorAll.Value = StandardColorType.Easing;
            SetColorEasing(node.DrawingValues.Sprite.ColorAll_Easing, start, end);
        }

        private static void SetUniformScaleFixed(EffData.Node node, float s)
        {
            node.ScalingValues.Type.Value = ScaleValues.ParamaterType.Fixed;
            node.ScalingValues.Fixed.Scale.X.Value = s;
            node.ScalingValues.Fixed.Scale.Y.Value = s;
            node.ScalingValues.Fixed.Scale.Z.Value = s;
        }

        private static void SetVectorRandom(
            EffData.Value.Vector3DWithRandom vec,
            float x, float y, float z,
            float xAmp, float yAmp, float zAmp)
        {
            vec.X.Center = x;
            vec.X.Amplitude = xAmp;
            vec.Y.Center = y;
            vec.Y.Amplitude = yAmp;
            vec.Z.Center = z;
            vec.Z.Amplitude = zAmp;
        }

        private static void SetColorEasing(ColorEasingParamater easing, Color32 start, Color32 end)
        {
            easing.Start.R.Center = start.r;
            easing.Start.G.Center = start.g;
            easing.Start.B.Center = start.b;
            easing.Start.A.Center = start.a;
            easing.End.R.Center = end.r;
            easing.End.G.Center = end.g;
            easing.End.B.Center = end.b;
            easing.End.A.Center = end.a;
        }
    }
}
