using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Source.Player;

namespace Source.Editor
{
    /// <summary>
    /// Builds a small, reusable Vanar Sena set from the project's rigged Hanuman model.
    /// The Hanuman mesh and animation source assets remain shared and unchanged.
    /// </summary>
    public static class VanarSenaBuilderEditor
    {
        private const string SourcePrefabPath = "Assets/Prefabs/Characters/Hanuman_Character.prefab";
        private const string OutputFolder = "Assets/Prefabs/Characters/VanarSena";
        private const string MaterialFolder = "Assets/Art/Characters/VanarSena/Materials";
        private const string ControllerPath = "Assets/Art/Characters/Hanuman/Animations/Hanuman_AnimatorController.controller";

        private sealed class Variant
        {
            public string Name;
            public float Scale;
            public Color Fur;
            public Color Cloth;
            public Color Gold;
            public PropKind Prop;
            public Build Body;
        }

        private enum PropKind { None, Spear, Boulder }
        private enum Build { Scout, Spearman, BoulderBearer, Captain }

        [MenuItem("Project Ayodhya/Build Vanar Sena Character Set")]
        public static void BuildVanarSenaCharacterSet()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
            if (source == null)
            {
                Debug.LogError("[Project Ayodhya] Build Hanuman 3D Character & Gada first. Missing " + SourcePrefabPath);
                return;
            }

            EnsureFolder("Assets/Art/Characters", "VanarSena");
            EnsureFolder("Assets/Art/Characters/VanarSena", "Materials");
            EnsureFolder("Assets/Prefabs/Characters", "VanarSena");

            Variant[] variants =
            {
                new Variant { Name = "Vanar_Scout", Scale = 0.86f, Fur = new Color(0.73f, 0.43f, 0.24f), Cloth = new Color(0.12f, 0.32f, 0.68f), Gold = new Color(0.32f, 0.42f, 0.20f), Prop = PropKind.None, Body = Build.Scout },
                new Variant { Name = "Vanar_Spearman", Scale = 1.02f, Fur = new Color(0.56f, 0.30f, 0.18f), Cloth = new Color(0.82f, 0.24f, 0.08f), Gold = new Color(0.56f, 0.31f, 0.12f), Prop = PropKind.Spear, Body = Build.Spearman },
                new Variant { Name = "Vanar_BoulderBearer", Scale = 1.02f, Fur = new Color(0.82f, 0.55f, 0.32f), Cloth = new Color(0.91f, 0.48f, 0.07f), Gold = new Color(0.49f, 0.29f, 0.12f), Prop = PropKind.Boulder, Body = Build.BoulderBearer },
                new Variant { Name = "Vanar_Captain", Scale = 1.08f, Fur = new Color(0.62f, 0.34f, 0.20f), Cloth = new Color(0.68f, 0.09f, 0.12f), Gold = new Color(1f, 0.72f, 0.18f), Prop = PropKind.Spear, Body = Build.Captain }
            };

            List<GameObject> built = new List<GameObject>();
            foreach (Variant variant in variants)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                instance.name = variant.Name;
                instance.transform.localScale = Vector3.one * variant.Scale;
                ApplyPalette(instance, variant);
                ApplySilhouette(instance, variant);
                RemoveGada(instance);
                AddProp(instance, variant.Prop, variant.Name);
                EnsureShowcaseDriver(instance);
                string path = OutputFolder + "/" + variant.Name + ".prefab";
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
                built.Add(saved);
                Object.DestroyImmediate(instance);
            }

            BuildLineup(built);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Project Ayodhya] Built four Vanar Sena variants and a preview lineup in " + OutputFolder);
        }

        private static void ApplySilhouette(GameObject instance, Variant variant)
        {
            ScaleBone(instance, "Head", variant.Body == Build.Scout ? new Vector3(0.90f, 0.92f, 0.88f) :
                variant.Body == Build.BoulderBearer ? new Vector3(1.16f, 1.08f, 1.12f) : Vector3.one);
            ScaleBone(instance, "Chest", variant.Body == Build.Scout ? new Vector3(0.78f, 0.94f, 0.82f) :
                variant.Body == Build.BoulderBearer ? new Vector3(1.34f, 1.12f, 1.18f) :
                variant.Body == Build.Captain ? new Vector3(1.18f, 1.05f, 1.10f) : new Vector3(0.96f, 1.10f, 0.96f));
            ScaleBone(instance, "Hips", variant.Body == Build.Scout ? new Vector3(0.86f, 1.02f, 0.88f) :
                variant.Body == Build.BoulderBearer ? new Vector3(1.23f, 1.08f, 1.18f) : Vector3.one);
            ScaleBone(instance, "LeftUpperArm", variant.Body == Build.BoulderBearer ? new Vector3(1.26f, 1.12f, 1.25f) : Vector3.one);
            ScaleBone(instance, "RightUpperArm", variant.Body == Build.BoulderBearer ? new Vector3(1.26f, 1.12f, 1.25f) : Vector3.one);
            ScaleBone(instance, "LeftUpperLeg", variant.Body == Build.BoulderBearer ? new Vector3(1.16f, 1.10f, 1.14f) : Vector3.one);
            ScaleBone(instance, "RightUpperLeg", variant.Body == Build.BoulderBearer ? new Vector3(1.16f, 1.10f, 1.14f) : Vector3.one);

            // Tail arcs add a different read to each silhouette when viewed in profile.
            Transform tail = FindDeep(instance.transform, "Tail1");
            if (tail != null)
            {
                tail.localRotation = Quaternion.Euler(variant.Body == Build.Scout ? -18f : variant.Body == Build.Captain ? 22f : 0f, 0f, 0f);
                tail.localScale = variant.Body == Build.Scout ? new Vector3(0.82f, 0.82f, 0.82f) :
                    variant.Body == Build.BoulderBearer ? new Vector3(1.25f, 1.2f, 1.2f) : Vector3.one;
            }

            switch (variant.Body)
            {
                case Build.Scout:
                    AddHeadpiece(instance, variant.Name, new Color(0.12f, 0.34f, 0.18f), false);
                    AddBandolier(instance, variant.Name, new Color(0.32f, 0.18f, 0.08f));
                    break;
                case Build.Spearman:
                    AddHeadpiece(instance, variant.Name, variant.Gold, true);
                    AddShoulderPads(instance, variant.Name, variant.Gold, 0.23f);
                    break;
                case Build.BoulderBearer:
                    AddHeadpiece(instance, variant.Name, new Color(0.54f, 0.28f, 0.10f), false);
                    AddBandolier(instance, variant.Name, new Color(0.28f, 0.15f, 0.08f));
                    AddShoulderPads(instance, variant.Name, variant.Gold, 0.30f);
                    break;
                case Build.Captain:
                    AddHeadpiece(instance, variant.Name, variant.Gold, true);
                    AddShoulderPads(instance, variant.Name, variant.Gold, 0.34f);
                    AddBandolier(instance, variant.Name, new Color(0.84f, 0.66f, 0.22f));
                    break;
            }
        }

        private static void ScaleBone(GameObject instance, string boneName, Vector3 scale)
        {
            Transform bone = FindDeep(instance.transform, boneName);
            if (bone != null) bone.localScale = Vector3.Scale(bone.localScale, scale);
        }

        private static void AddHeadpiece(GameObject root, string name, Color color, bool crest)
        {
            Material mat = MakePropMaterial(name + "_Headpiece", color, 0.45f);
            Transform head = FindDeep(root.transform, "Head");
            Transform parent = head != null ? head : root.transform;
            CreatePrimitivePart("Headband", parent, PrimitiveType.Cylinder, new Vector3(0f, 0.34f, 0f), new Vector3(0.25f, 0.032f, 0.25f), mat);
            if (crest)
            {
                CreatePrimitivePart("Crest", parent, PrimitiveType.Capsule, new Vector3(0f, 0.48f, 0f), new Vector3(0.075f, 0.15f, 0.06f), mat);
            }
            else
            {
                Material feather = MakePropMaterial(name + "_Feather", color * 0.72f, 0.05f);
                CreatePrimitivePart("ScoutFeather", parent, PrimitiveType.Capsule, new Vector3(0.16f, 0.45f, 0f), new Vector3(0.045f, 0.15f, 0.03f), feather);
            }
        }

        private static void AddShoulderPads(GameObject root, string name, Color color, float size)
        {
            Material mat = MakePropMaterial(name + "_ShoulderArmor", color, 0.62f);
            CreatePrimitivePart("LeftShoulderGuard", root.transform, PrimitiveType.Sphere, new Vector3(-0.34f, 1.47f, 0f), new Vector3(size, size * 0.66f, size * 0.78f), mat);
            CreatePrimitivePart("RightShoulderGuard", root.transform, PrimitiveType.Sphere, new Vector3(0.34f, 1.47f, 0f), new Vector3(size, size * 0.66f, size * 0.78f), mat);
        }

        private static void AddBandolier(GameObject root, string name, Color color)
        {
            Material mat = MakePropMaterial(name + "_CrossStrap", color, 0.1f);
            GameObject strap = CreatePrimitivePart("CrossBodyStrap", root.transform, PrimitiveType.Capsule, new Vector3(0f, 1.33f, -0.27f), new Vector3(0.08f, 0.56f, 0.06f), mat);
            strap.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
        }

        private static GameObject CreatePrimitivePart(string name, Transform parent, PrimitiveType primitive, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            return part;
        }

        private static void ApplyPalette(GameObject instance, Variant variant)
        {
            SkinnedMeshRenderer renderer = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            if (renderer == null) return;

            Material[] sourceMaterials = renderer.sharedMaterials;
            Material[] materials = new Material[sourceMaterials.Length];
            for (int i = 0; i < sourceMaterials.Length; i++)
            {
                Material source = sourceMaterials[i];
                if (source == null) continue;
                string materialName = variant.Name + "_" + source.name;
                string materialPath = MaterialFolder + "/" + materialName + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(source);
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                else
                {
                    material.CopyPropertiesFromMaterial(source);
                }
                material.name = materialName;
                Color tint = i == 0 ? variant.Fur : (i == 2 ? variant.Cloth : (i == 3 ? variant.Gold : Color.white));
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
                if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
                materials[i] = material;
            }
            renderer.sharedMaterials = materials;
        }

        private static void RemoveGada(GameObject instance)
        {
            Transform hand = FindDeep(instance.transform, "Hanuman_Gada_Hand");
            Transform shoulder = FindDeep(instance.transform, "Hanuman_Gada_Shoulder");
            if (hand != null) Object.DestroyImmediate(hand.gameObject);
            if (shoulder != null) Object.DestroyImmediate(shoulder.gameObject);
            HanumanAnimationDriver driver = instance.GetComponent<HanumanAnimationDriver>();
            if (driver != null) Object.DestroyImmediate(driver);
        }

        private static void AddProp(GameObject instance, PropKind kind, string name)
        {
            if (kind == PropKind.None) return;
            Transform socket = FindDeep(instance.transform, "RightHandSocket");
            if (socket == null) socket = instance.transform;

            if (kind == PropKind.Spear)
            {
                GameObject spear = new GameObject(name + "_Spear");
                spear.transform.SetParent(socket, false);
                spear.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                spear.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
                Material wood = MakePropMaterial(name + "_SpearWood", new Color(0.28f, 0.12f, 0.055f), 0.15f);
                Material metal = MakePropMaterial(name + "_SpearGold", new Color(0.83f, 0.59f, 0.18f), 0.72f);
                CreateCylinder("Shaft", spear.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.055f, 0.72f, 0.055f), wood);
                CreateCone("SpearTip", spear.transform, new Vector3(0f, 1.52f, 0f), new Vector3(0.12f, 0.24f, 0.12f), metal);
            }
            else
            {
                GameObject boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                boulder.name = name + "_Boulder";
                boulder.transform.SetParent(instance.transform, false);
                // Set it against the back as a strapped load so it visibly rests on the body.
                boulder.transform.localPosition = new Vector3(-0.52f, 1.90f, -0.20f);
                boulder.transform.localScale = new Vector3(0.72f, 0.66f, 0.60f);
                Collider collider = boulder.GetComponent<Collider>();
                if (collider != null) Object.DestroyImmediate(collider);
                Renderer renderer = boulder.GetComponent<Renderer>();
                renderer.sharedMaterial = MakePropMaterial(name + "_BoulderStone", new Color(0.37f, 0.34f, 0.30f), 0.02f);
            }
        }

        private static void CreateCylinder(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
        }

        private static void CreateCone(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Mesh mesh = new Mesh { name = name + "Mesh" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0f, 1f, 0f)
            };
            mesh.triangles = new[] { 0, 1, 4, 1, 2, 4, 2, 3, 4, 3, 0, 4, 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Material MakePropMaterial(string name, Color color, float metallic)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            string path = MaterialFolder + "/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(material, path);
                return material;
            }
            existing.CopyPropertiesFromMaterial(material);
            Object.DestroyImmediate(material);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void EnsureShowcaseDriver(GameObject instance)
        {
            Animator animator = instance.GetComponent<Animator>();
            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (animator != null && controller != null) animator.runtimeAnimatorController = controller;
            VanarSenaAnimationDriver driver = instance.GetComponent<VanarSenaAnimationDriver>();
            if (driver == null) driver = instance.AddComponent<VanarSenaAnimationDriver>();
            SerializedObject serializedDriver = new SerializedObject(driver);
            int nameSeed = 0;
            foreach (char character in instance.name) nameSeed += character;
            serializedDriver.FindProperty("_startDelay").floatValue = (nameSeed % 250) / 100f;
            serializedDriver.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(instance);
        }

        private static void BuildLineup(List<GameObject> variants)
        {
            GameObject root = new GameObject("Vanar_Sena_Lineup");
            for (int i = 0; i < variants.Count; i++)
            {
                GameObject character = (GameObject)PrefabUtility.InstantiatePrefab(variants[i]);
                character.transform.SetParent(root.transform, false);
                character.transform.localPosition = new Vector3((i - 1.5f) * 1.9f, 0f, 0f);
                character.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                character.name = variants[i].name;
            }
            PrefabUtility.SaveAsPrefabAsset(root, OutputFolder + "/Vanar_Sena_Lineup.prefab");
            Object.DestroyImmediate(root);
        }

        private static Transform FindDeep(Transform root, string target)
        {
            if (root.name == target) return root;
            foreach (Transform child in root)
            {
                Transform found = FindDeep(child, target);
                if (found != null) return found;
            }
            return null;
        }

        private static void EnsureFolder(string parent, string name)
        {
            string path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
