using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Source.UI;

namespace Source.Editor
{
    /// <summary>
    /// Builds reusable, URP-ready character prefabs from the Blender FBXs and
    /// replaces the two Chapter 7 stand-ins without rebuilding the chapter.
    /// </summary>
    public static class Chapter7ModelInstaller
    {
        const string Art = "Assets/Art/Chapter7/Models/";
        const string CharacterPrefabs = "Assets/Prefabs/Characters/";
        const string EnemyPrefabs = "Assets/Prefabs/Enemies/";
        const string MaterialFolder = "Assets/Art/Chapter7/Materials";
        const string ChapterScenePath = "Assets/Scenes/Chapter7_RiseOfDashanan.unity";

        sealed class CharacterAsset
        {
            public string Name;
            public string Model;
            public string Prefab;
            public string SceneName;
            public float Height;
        }

        static readonly CharacterAsset[] Characters =
        {
            new CharacterAsset { Name="Mahadeva Shiva", Model=Art+"Mahadeva_Shiva.fbx", Prefab=CharacterPrefabs+"Mahadeva_Shiva.prefab", SceneName="Mahadeva", Height=2.35f },
            new CharacterAsset { Name="Vibhishana", Model=Art+"Vibhishana.fbx", Prefab=CharacterPrefabs+"Vibhishana_Character.prefab", SceneName="Vibhishana", Height=1.9f },
            new CharacterAsset { Name="Kumbhakarna Giant", Model=Art+"Kumbhakarna_Giant.fbx", Prefab=EnemyPrefabs+"Kumbhakarna_Giant.prefab", SceneName=null, Height=5.8f }
        };

        [MenuItem("Project Ayodhya/Install Chapter 7 Character Models")]
        public static void Install()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play Mode before installing Chapter 7 character models.");

            EnsureFolder("Assets/Art/Chapter7", "Materials");
            foreach (var character in Characters)
                ConfigureModel(character.Model);

            AssetDatabase.Refresh();
            foreach (var character in Characters)
                CreatePrefab(character);

            ReplaceChapterActors();
            AssetDatabase.SaveAssets();
            Debug.Log("Chapter 7 character prefabs installed. Kumbhakarna is available as a 5.8 m giant prefab.");
        }

        static void ConfigureModel(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                throw new FileNotFoundException("Blender model was not imported: " + path);

            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importConstraints = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            // FBX is exported at metre scale from Blender; keep Unity's root scale neutral.
            importer.globalScale = 1f;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.weldVertices = true;
            importer.generateSecondaryUV = false;
            importer.SaveAndReimport();
        }

        static void CreatePrefab(CharacterAsset character)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(character.Model);
            if (source == null)
                throw new FileNotFoundException("Could not load Blender model: " + character.Model);

            var preview = EditorSceneManager.NewPreviewScene();
            GameObject wrapper = null;
            try
            {
                wrapper = new GameObject(character.Name);
                SceneManager.MoveGameObjectToScene(wrapper, preview);
                var model = PrefabUtility.InstantiatePrefab(source, preview) as GameObject;
                if (model == null)
                    throw new InvalidOperationException("Could not instantiate model " + character.Model);

                model.transform.SetParent(wrapper.transform, false);
                model.transform.localPosition = Vector3.zero;

                var renderers = model.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                    throw new InvalidOperationException("The imported model has no renderers: " + character.Model);

                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                if (bounds.size.y < .1f)
                    throw new InvalidOperationException("The imported model is not upright on Unity's Y axis: " + character.Model);

                float normalization = character.Height / bounds.size.y;
                model.transform.localScale *= normalization;
                model.transform.localPosition += Vector3.down * (bounds.min.y * normalization);

                ApplyUrpMaterials(model, character.Name);
                PrefabUtility.SaveAsPrefabAsset(wrapper, character.Prefab);
                Debug.Log($"Created {character.Prefab}: height {character.Height:0.0} m, {renderers.Length} renderers before material batching.");
            }
            finally
            {
                if (wrapper != null)
                    UnityEngine.Object.DestroyImmediate(wrapper);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        static void ApplyUrpMaterials(GameObject model, string characterName)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null)
                throw new InvalidOperationException("No supported lit shader was found for character materials.");

            var converted = AssetDatabase.LoadAllAssetsAtPath(Art + (characterName == "Mahadeva Shiva" ? "Mahadeva_Shiva.fbx" : characterName == "Vibhishana" ? "Vibhishana.fbx" : "Kumbhakarna_Giant.fbx"))
                .OfType<Material>()
                .GroupBy(m => m.name)
                .ToDictionary(group => group.Key, group => ConvertMaterial(group.First(), characterName, shader, GetReferenceMaterial(characterName, group.First())));

            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != null && converted.TryGetValue(materials[i].name, out var replacement))
                        materials[i] = replacement;
                }
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }

        static Material GetReferenceMaterial(string characterName, Material source)
        {
            int slot = GetReferenceMaterialSlot(source);
            if (slot < 0 || slot > 4)
                return null;

            string sourceCharacter = characterName == "Mahadeva Shiva" ? "Rama" : "Lakshmana";
            string[] slots = sourceCharacter == "Rama"
                ? new[] { "Skin", "Hair", "Dhoti", "Angavastram", "GoldOrnaments" }
                : new[] { "Skin", "Hair", "Dhoti", "Angavastram", "Ornaments" };
            return AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Characters/{sourceCharacter}/Materials/{sourceCharacter}_{slots[slot]}.mat");
        }

        static int GetReferenceMaterialSlot(Material source)
        {
            int marker = source.name.LastIndexOf("_Material_", StringComparison.Ordinal);
            if (marker < 0) return -1;
            int start = marker + "_Material_".Length;
            int end = start;
            while (end < source.name.Length && char.IsDigit(source.name[end])) end++;
            return int.TryParse(source.name.Substring(start, end - start), out var slot) ? slot : -1;
        }

        static Color GetCharacterTint(string characterName, int slot, Color fallback)
        {
            Color[][] palettes =
            {
                new[] { new Color(.48f,.66f,.88f), new Color(.22f,.18f,.17f), new Color(.83f,.64f,.35f), new Color(.72f,.31f,.10f), new Color(.83f,.65f,.24f) },
                new[] { new Color(.86f,.70f,.56f), new Color(.19f,.14f,.12f), new Color(.39f,.10f,.15f), new Color(.12f,.39f,.38f), new Color(.84f,.65f,.23f) },
                new[] { new Color(.65f,.43f,.30f), new Color(.15f,.10f,.08f), new Color(.38f,.045f,.075f), new Color(.55f,.12f,.08f), new Color(.77f,.57f,.25f) }
            };

            int characterIndex = characterName == "Mahadeva Shiva" ? 0 : characterName == "Vibhishana" ? 1 : 2;
            return slot >= 0 && slot < palettes[characterIndex].Length ? palettes[characterIndex][slot] : fallback;
        }

        static Material ConvertMaterial(Material source, string characterName, Shader shader, Material reference)
        {
            string path = MaterialFolder + "/" + Safe(characterName) + "_" + Safe(source.name) + ".mat";
            var converted = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (converted == null)
            {
                converted = new Material(shader) { name = Safe(characterName) + " " + source.name };
                AssetDatabase.CreateAsset(converted, path);
            }
            else
            {
                converted.shader = shader;
            }

            int materialSlot = GetReferenceMaterialSlot(source);
            // The importer does not preserve Blender's layered texture/tint nodes,
            // so use the game's established character textures with a chapter tint.
            Color sourceColor = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
            Color baseColor = reference == null ? sourceColor : GetCharacterTint(characterName, materialSlot, sourceColor);
            converted.color = baseColor;
            if (converted.HasProperty("_BaseColor")) converted.SetColor("_BaseColor", baseColor);
            Material textureSource = source;
            string sourceTextureProperty = source.HasProperty("_BaseMap") && source.GetTexture("_BaseMap") != null ? "_BaseMap" : source.HasProperty("_MainTex") && source.GetTexture("_MainTex") != null ? "_MainTex" : null;
            if (sourceTextureProperty == null && reference != null)
            {
                textureSource = reference;
                sourceTextureProperty = reference.HasProperty("_BaseMap") && reference.GetTexture("_BaseMap") != null ? "_BaseMap" : reference.HasProperty("_MainTex") && reference.GetTexture("_MainTex") != null ? "_MainTex" : null;
            }
            if (sourceTextureProperty != null)
            {
                var baseTexture = textureSource.GetTexture(sourceTextureProperty);
                if (baseTexture != null)
                {
                    if (converted.HasProperty("_BaseMap")) converted.SetTexture("_BaseMap", baseTexture);
                    if (converted.HasProperty("_MainTex")) converted.SetTexture("_MainTex", baseTexture);
                    var textureScale = textureSource.GetTextureScale(sourceTextureProperty);
                    var textureOffset = textureSource.GetTextureOffset(sourceTextureProperty);
                    if (converted.HasProperty("_BaseMap"))
                    {
                        converted.SetTextureScale("_BaseMap", textureScale);
                        converted.SetTextureOffset("_BaseMap", textureOffset);
                    }
                    if (converted.HasProperty("_MainTex"))
                    {
                        converted.SetTextureScale("_MainTex", textureScale);
                        converted.SetTextureOffset("_MainTex", textureOffset);
                    }
                }
            }
            float metallic = source.HasProperty("_Metallic") ? source.GetFloat("_Metallic") : 0f;
            if (source.name.IndexOf("gold", StringComparison.OrdinalIgnoreCase) >= 0) metallic = Mathf.Max(metallic, .48f);
            if (converted.HasProperty("_Metallic")) converted.SetFloat("_Metallic", metallic);
            float smoothness = source.name.IndexOf("gold", StringComparison.OrdinalIgnoreCase) >= 0 ? .62f : .32f;
            if (converted.HasProperty("_Smoothness")) converted.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(converted);
            return converted;
        }

        static void ReplaceChapterActors()
        {
            var scene = SceneManager.GetSceneByPath(ChapterScenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            var previousActive = SceneManager.GetActiveScene();
            if (openedHere)
                scene = EditorSceneManager.OpenScene(ChapterScenePath, OpenSceneMode.Additive);

            try
            {
                SceneManager.SetActiveScene(scene);
                var controller = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Chapter7Dashanan>(true))
                    .FirstOrDefault();
                if (controller == null)
                    throw new InvalidOperationException("Chapter7Dashanan was not found in " + ChapterScenePath);

                foreach (var character in Characters.Where(x => x.SceneName != null))
                {
                    var oldActor = character.SceneName == "Mahadeva" ? controller.shiva : controller.brother;
                    if (oldActor == null)
                        throw new InvalidOperationException("The existing " + character.SceneName + " scene actor is missing.");
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(character.Prefab);
                    if (prefab == null)
                        throw new FileNotFoundException("Character prefab was not created: " + character.Prefab);

                    var old = oldActor;
                    var parent = old.parent;
                    var position = old.position;
                    var rotation = old.rotation;
                    var active = old.gameObject.activeSelf;
                    var replacement = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                    if (replacement == null)
                        throw new InvalidOperationException("Could not place prefab in Chapter 7: " + character.Prefab);

                    Undo.RegisterCreatedObjectUndo(replacement, "Replace Chapter 7 " + character.SceneName);
                    replacement.name = character.SceneName;
                    replacement.transform.SetParent(parent, true);
                    replacement.transform.SetPositionAndRotation(position, rotation);
                    replacement.transform.localScale = Vector3.one;
                    replacement.SetActive(active);

                    if (character.SceneName == "Mahadeva") controller.shiva = replacement.transform;
                    else controller.brother = replacement.transform;
                    Undo.DestroyObjectImmediate(old.gameObject);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save Chapter 7 after replacing the character models.");
            }
            finally
            {
                if (openedHere && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (previousActive.IsValid() && previousActive.isLoaded)
                    SceneManager.SetActiveScene(previousActive);
            }
        }

        static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }

        static string Safe(string value)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_');
            return value.Replace(' ', '_').Replace('•', '_').Replace('/', '_').Replace('\\', '_');
        }
    }
}
