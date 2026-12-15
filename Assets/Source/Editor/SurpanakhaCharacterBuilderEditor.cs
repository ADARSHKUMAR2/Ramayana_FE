using UnityEditor;
using UnityEngine;
using Source.Player;

namespace Source.Editor
{
    /// <summary>
    /// Builds a dedicated rigged 3D character prefab for Surpanakha from the project's articulated
    /// humanoid female rig, with distinct Rakshasi twilight palette, crescent diadem, pauldrons, and mantle.
    /// </summary>
    public static class SurpanakhaCharacterBuilderEditor
    {
        private const string SourcePrefabPath = "Assets/Prefabs/Characters/Sita_Character.prefab";
        private const string OutputPrefabPath = "Assets/Prefabs/Characters/Surpanakha_Character.prefab";
        private const string MaterialFolder = "Assets/Art/Characters/Surpanakha/Materials";

        [MenuItem("Project Ayodhya/Build Surpanakha 3D Character")]
        public static GameObject BuildSurpanakhaPrefab()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
            if (source == null)
            {
                Debug.LogError("[Project Ayodhya] Missing base prefab at " + SourcePrefabPath);
                return null;
            }

            EnsureFolder("Assets/Art/Characters", "Surpanakha");
            EnsureFolder("Assets/Art/Characters/Surpanakha", "Materials");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Characters");

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = "Surpanakha_Character";
            instance.transform.localScale = Vector3.one * 1.06f;

            RemoveSitaSpecificComponents(instance);
            TuneCharacterController(instance);
            ApplySurpanakhaMaterials(instance);
            ApplySilhouetteAndAccessories(instance);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, OutputPrefabPath);
            Object.DestroyImmediate(instance);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Project Ayodhya] Built Surpanakha 3D Character prefab at " + OutputPrefabPath);
            return saved;
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static void RemoveSitaSpecificComponents(GameObject root)
        {
            SitaAnimationDriver sitaDriver = root.GetComponent<SitaAnimationDriver>();
            if (sitaDriver != null) Object.DestroyImmediate(sitaDriver);

            Transform lotus = FindDeep(root.transform, "Sita_Lotus");
            if (lotus != null) Object.DestroyImmediate(lotus.gameObject);
        }

        private static void TuneCharacterController(GameObject root)
        {
            CharacterController cc = root.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.center = new Vector3(0f, 0.90f, 0f);
                cc.height = 1.80f;
                cc.radius = 0.32f;
            }
        }

        private static void ApplySurpanakhaMaterials(GameObject root)
        {
            SkinnedMeshRenderer smr = root.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null) return;

            smr.gameObject.name = "Surpanakha_Mesh";
            Material[] sourceMats = smr.sharedMaterials;
            Material[] newMats = new Material[sourceMats.Length];

            // Submeshes: 0=Skin, 1=Hair, 2=Saree, 3=Blouse, 4=Ornaments
            Color[] tints =
            {
                new Color(0.68f, 0.56f, 0.62f, 1f), // Twilight dusk complexion (keeps eye/facial UVs)
                new Color(0.12f, 0.10f, 0.15f, 1f), // Obsidian hair
                new Color(0.46f, 0.09f, 0.22f, 1f), // Deep crimson-plum silk saree
                new Color(0.18f, 0.06f, 0.14f, 1f), // Dark maroon-obsidian bodice
                new Color(0.90f, 0.60f, 0.18f, 1f), // Burnished Rakshasi gold ornaments
            };
            string[] names = { "Surpanakha_Skin", "Surpanakha_Hair", "Surpanakha_Saree", "Surpanakha_Blouse", "Surpanakha_Ornaments" };

            for (int i = 0; i < sourceMats.Length; i++)
            {
                Material src = sourceMats[i];
                if (src == null) continue;

                string matName = i < names.Length ? names[i] : "Surpanakha_Mat_" + i;
                string matPath = MaterialFolder + "/" + matName + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(src);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    mat.CopyPropertiesFromMaterial(src);
                }

                mat.name = matName;
                Color tint = i < tints.Length ? tints[i] : Color.white;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
                EditorUtility.SetDirty(mat);
                newMats[i] = mat;
            }

            smr.sharedMaterials = newMats;
        }

        private static void ApplySilhouetteAndAccessories(GameObject root)
        {
            ScaleBone(root.transform, "Chest", new Vector3(1.06f, 1.03f, 1.04f));
            ScaleBone(root.transform, "UpperChest", new Vector3(1.05f, 1.02f, 1.03f));

            Material goldMat = CreateAccessoryMat("Surpanakha_CrownGold", new Color(0.88f, 0.58f, 0.16f), 0.82f, 0.68f);
            Material rubyMat = CreateAccessoryMat("Surpanakha_RubyGem", new Color(0.88f, 0.10f, 0.18f), 0.25f, 0.85f);
            Material mantleMat = CreateAccessoryMat("Surpanakha_Mantle", new Color(0.24f, 0.05f, 0.12f), 0.08f, 0.32f);

            // Crescent Rakshasi diadem & horned crest on Head
            Transform head = FindDeep(root.transform, "Head");
            Transform headParent = head != null ? head : root.transform;

            GameObject crownBand = CreatePart("Surpanakha_DiademBand", headParent, PrimitiveType.Cylinder,
                new Vector3(0f, 0.155f, 0.005f), Quaternion.identity, new Vector3(0.21f, 0.018f, 0.22f), goldMat);
            CreatePart("Surpanakha_RubyBrow", crownBand.transform, PrimitiveType.Sphere,
                new Vector3(0f, 0.1f, 0.50f), Quaternion.identity, new Vector3(0.18f, 1.8f, 0.14f), rubyMat);

            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(side < 0 ? "Surpanakha_HornCrest_L" : "Surpanakha_HornCrest_R",
                    headParent, PrimitiveType.Capsule,
                    new Vector3(side * 0.078f, 0.23f, 0.01f),
                    Quaternion.Euler(0f, 0f, side * -28f),
                    new Vector3(0.026f, 0.075f, 0.024f), goldMat);
            }

            // Sharp bronze shoulder accents & obsidian-crimson cape mantle
            Transform upperChest = FindDeep(root.transform, "UpperChest");
            if (upperChest != null)
            {
                GameObject mantle = CreatePart("Surpanakha_CapeMantle", upperChest, PrimitiveType.Cube,
                    new Vector3(0f, -0.22f, -0.14f), Quaternion.Euler(12f, 0f, 0f),
                    new Vector3(0.36f, 0.64f, 0.025f), mantleMat);
                mantle.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            }

            foreach (string sideName in new[] { "LeftShoulder", "RightShoulder" })
            {
                Transform sh = FindDeep(root.transform, sideName);
                if (sh != null)
                {
                    CreatePart(sideName + "_Pauldron", sh, PrimitiveType.Sphere,
                        new Vector3(0f, 0.05f, 0f), Quaternion.identity,
                        new Vector3(0.12f, 0.07f, 0.11f), goldMat);
                }
            }

            Transform leftHandSocket = FindDeep(root.transform, "LeftHandSocket");
            if (leftHandSocket != null)
            {
                GameObject orb = CreatePart("Surpanakha_IllusionOrb", leftHandSocket, PrimitiveType.Sphere,
                    new Vector3(0f, 0.04f, 0.02f), Quaternion.identity,
                    new Vector3(0.09f, 0.09f, 0.09f), rubyMat);
                Light glow = orb.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = new Color(0.95f, 0.18f, 0.35f);
                glow.range = 4.5f;
                glow.intensity = 1.6f;
            }
        }

        private static Material CreateAccessoryMat(string matName, Color color, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string path = MaterialFolder + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreatePart(
            string name, Transform parent, PrimitiveType type,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            return go;
        }

        private static void ScaleBone(Transform root, string boneName, Vector3 scale)
        {
            Transform b = FindDeep(root, boneName);
            if (b != null) b.localScale = Vector3.Scale(b.localScale, scale);
        }

        private static Transform FindDeep(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindDeep(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
