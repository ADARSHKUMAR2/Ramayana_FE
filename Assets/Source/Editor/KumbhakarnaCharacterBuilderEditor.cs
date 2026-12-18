using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Source.Editor
{
    /// <summary>
    /// Builds a clean, articulated, rigged 3D Kumbhakarna Giant prefab with
    /// full Animator locomotion/combat clips, sculpted war armor & crown,
    /// and a heavy bronze-gold War Gada held cleanly inside WeaponHandSocket.
    /// </summary>
    public static class KumbhakarnaCharacterBuilderEditor
    {
        public const string PrefabPath = "Assets/Prefabs/Enemies/Kumbhakarna_Giant.prefab";
        private const string SourceRakshasaPrefab = "Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab";
        private const string KumbhArtRoot = "Assets/Art/Characters/Enemies/Kumbhakarna";
        private const string MeshFolder = KumbhArtRoot + "/Meshes";
        private const string MatFolder = KumbhArtRoot + "/Materials";

        private const int Gold = 0, Bronze = 1, Ruby = 2, Haft = 3;

        private sealed class LatheMeshBuilder
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<int>[] _indices = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };

            public void Profile(int matIndex, Vector3 center, int sides,
                params (float y, float width, float depth, float shiftX)[] rings)
            {
                int start = _vertices.Count;
                for (int j = 0; j < rings.Length; j++)
                {
                    var r = rings[j];
                    for (int i = 0; i < sides; i++)
                    {
                        float angle = i * Mathf.PI * 2f / sides;
                        _vertices.Add(center + new Vector3(
                            r.shiftX + r.width * Mathf.Cos(angle),
                            r.y,
                            r.depth * Mathf.Sin(angle)));
                        if (j == 0) continue;
                        int a = start + (j - 1) * sides + i;
                        int b = start + (j - 1) * sides + (i + 1) % sides;
                        _indices[matIndex].AddRange(new[] { a, a + sides, b, b, a + sides, b + sides });
                    }
                }
            }

            public void Attach(Transform parent, string assetName, Material[] materials)
            {
                string path = MeshFolder + "/" + assetName + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    mesh = new Mesh { name = assetName };
                    AssetDatabase.CreateAsset(mesh, path);
                }
                mesh.Clear();
                mesh.SetVertices(_vertices);
                mesh.subMeshCount = _indices.Length;
                for (int i = 0; i < _indices.Length; i++) mesh.SetTriangles(_indices[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);

                GameObject go = new GameObject(assetName, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterials = materials;
            }
        }

        [MenuItem("Project Ayodhya/Build Kumbhakarna Giant Character")]
        public static GameObject BuildKumbhakarnaPrefab()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourceRakshasaPrefab);
            if (source == null)
            {
                Debug.LogError("[Project Ayodhya] Missing source rigged Rakshasa prefab at " + SourceRakshasaPrefab);
                return null;
            }

            EnsureFolders();

            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                root.name = "Kumbhakarna_Giant";
                root.transform.localScale = Vector3.one * 2.65f;

                // Remove gameplay-specific AI/overhead bar clutter so Chapter12Battle & cutscenes drive Animator cleanly
                Transform overhead = root.transform.Find("OverheadHealthBar");
                if (overhead != null) Object.DestroyImmediate(overhead.gameObject);

                foreach (MonoBehaviour mb in root.GetComponents<MonoBehaviour>())
                {
                    Object.DestroyImmediate(mb);
                }

                // Apply clean Kumbhakarna skin/dhoti/armor material palette without mutating Rakshasa_Enemy
                ApplyKumbhakarnaBodyMaterials(root);

                // Replace Rakshasa_Trishul inside WeaponHandSocket with Kumbhakarna's War Gada gripped in-hand
                Material[] armorMats =
                {
                    CreateLitMat("Kumbh_AntiqueGold", new Color(0.92f, 0.66f, 0.22f), 0.78f, 0.62f),
                    CreateLitMat("Kumbh_WarBronze", new Color(0.32f, 0.21f, 0.14f), 0.68f, 0.48f),
                    CreateLitMat("Kumbh_CrownRuby", new Color(0.82f, 0.06f, 0.10f), 0.25f, 0.78f),
                    CreateLitMat("Kumbh_SandalwoodHaft", new Color(0.36f, 0.20f, 0.10f), 0.08f, 0.34f)
                };

                Transform handSocket = root.transform.Find(
                    "Hips/Spine/Chest/UpperChest/RightShoulder/RightUpperArm/RightLowerArm/RightHand/WeaponHandSocket");
                if (handSocket != null)
                {
                    for (int i = handSocket.childCount - 1; i >= 0; i--)
                    {
                        Object.DestroyImmediate(handSocket.GetChild(i).gameObject);
                    }
                    BuildWarGadaInSocket(handSocket, armorMats);
                }

                Transform upperChest = root.transform.Find("Hips/Spine/Chest/UpperChest");
                if (upperChest != null)
                {
                    BuildShoulderArmorAndMedallion(upperChest, armorMats);
                    Transform head = upperChest.Find("Neck/Head");
                    if (head != null) BuildMukutCrown(head, armorMats);
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Project Ayodhya] Built rigged, animated Kumbhakarna_Giant prefab with in-hand War Gada at " + PrefabPath);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void ApplyKumbhakarnaBodyMaterials(GameObject root)
        {
            SkinnedMeshRenderer smr = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr == null) return;

            Material[] shared = smr.sharedMaterials;
            Material[] cloned = new Material[shared.Length];
            for (int i = 0; i < shared.Length; i++)
            {
                if (shared[i] == null) continue;
                string srcName = shared[i].name;
                string dstPath = MatFolder + "/Kumbh_Body_" + srcName + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(dstPath);
                if (mat == null)
                {
                    mat = new Material(shared[i]) { name = "Kumbh_Body_" + srcName };
                    AssetDatabase.CreateAsset(mat, dstPath);
                }

                string lower = srcName.ToLowerInvariant();
                if (lower.Contains("skin"))
                {
                    mat.SetColor("_BaseColor", new Color(0.46f, 0.28f, 0.20f)); // Deep umber-bronze giant skin
                    mat.SetFloat("_Smoothness", 0.36f);
                }
                else if (lower.Contains("dhoti") || lower.Contains("cloth"))
                {
                    mat.SetColor("_BaseColor", new Color(0.44f, 0.08f, 0.11f)); // Heavy royal maroon brocade
                    mat.SetFloat("_Smoothness", 0.30f);
                }
                else if (lower.Contains("gold") || lower.Contains("armor"))
                {
                    mat.SetColor("_BaseColor", new Color(0.88f, 0.62f, 0.20f));
                    mat.SetFloat("_Metallic", 0.78f);
                    mat.SetFloat("_Smoothness", 0.62f);
                }
                else if (lower.Contains("hair"))
                {
                    mat.SetColor("_BaseColor", new Color(0.08f, 0.09f, 0.13f));
                }

                EditorUtility.SetDirty(mat);
                cloned[i] = mat;
            }
            smr.sharedMaterials = cloned;
        }

        private static void BuildWarGadaInSocket(Transform handSocket, Material[] mats)
        {
            LatheMeshBuilder gada = new LatheMeshBuilder();
            // Pommel + grip passing cleanly through the closed fist at local y = 0
            gada.Profile(Gold, Vector3.zero, 16,
                (-0.34f, 0.00f, 0.00f, 0f),
                (-0.30f, 0.048f, 0.048f, 0f),
                (-0.22f, 0.030f, 0.030f, 0f));
            gada.Profile(Haft, Vector3.zero, 14,
                (-0.22f, 0.024f, 0.024f, 0f),
                ( 0.00f, 0.025f, 0.025f, 0f),
                ( 0.56f, 0.028f, 0.028f, 0f));
            // Ornamental gold collar & fluted giant bronze mace head
            gada.Profile(Gold, Vector3.zero, 18,
                (0.54f, 0.028f, 0.028f, 0f),
                (0.59f, 0.068f, 0.068f, 0f),
                (0.65f, 0.050f, 0.050f, 0f));
            gada.Profile(Bronze, Vector3.zero, 20,
                (0.65f, 0.050f, 0.050f, 0f),
                (0.75f, 0.145f, 0.145f, 0f),
                (0.92f, 0.185f, 0.185f, 0f),
                (1.08f, 0.140f, 0.140f, 0f),
                (1.18f, 0.055f, 0.055f, 0f));
            // Ribbed gold bands + ruby tip finial
            gada.Profile(Gold, Vector3.zero, 20,
                (0.89f, 0.192f, 0.192f, 0f),
                (0.92f, 0.200f, 0.200f, 0f),
                (0.95f, 0.192f, 0.192f, 0f));
            gada.Profile(Ruby, Vector3.zero, 12,
                (1.18f, 0.045f, 0.045f, 0f),
                (1.26f, 0.028f, 0.028f, 0f),
                (1.33f, 0.000f, 0.000f, 0f));

            gada.Attach(handSocket, "Kumbhakarna_Gada", mats);
        }

        private static void BuildMukutCrown(Transform headBone, Material[] mats)
        {
            LatheMeshBuilder crown = new LatheMeshBuilder();
            crown.Profile(Bronze, Vector3.zero, 24,
                (0.12f, 0.118f, 0.132f, 0f),
                (0.19f, 0.136f, 0.148f, 0f),
                (0.26f, 0.112f, 0.126f, 0f),
                (0.32f, 0.078f, 0.088f, 0f),
                (0.38f, 0.000f, 0.000f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float y = 0.128f + i * 0.05f;
                float r = 0.134f - 0.014f * i;
                crown.Profile(Gold, Vector3.zero, 24,
                    (y, r, r + 0.014f, 0f),
                    (y + 0.012f, r + 0.009f, r + 0.022f, 0f),
                    (y + 0.024f, r - 0.005f, r + 0.009f, 0f));
            }
            for (int i = -2; i <= 2; i++)
            {
                float h = 0.44f - 0.05f * Mathf.Abs(i);
                Vector3 pos = new Vector3(i * 0.056f, 0f, 0.142f - 0.012f * i * i);
                crown.Profile(Gold, pos, 8,
                    (0.145f, 0.025f, 0.020f, 0f),
                    (0.205f, 0.036f, 0.028f, 0f),
                    (h - 0.06f, 0.016f, 0.014f, 0.010f * i),
                    (h, 0f, 0f, 0.018f * i));
                crown.Profile(Ruby, pos + Vector3.forward * 0.028f, 6,
                    (0.165f, 0f, 0f, 0f),
                    (0.208f, 0.020f, 0.014f, 0f),
                    (0.252f, 0f, 0f, 0f));
            }
            crown.Attach(headBone, "Kumbhakarna_Crown", mats);
        }

        private static void BuildShoulderArmorAndMedallion(Transform upperChest, Material[] mats)
        {
            LatheMeshBuilder armor = new LatheMeshBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < 3; j++)
                {
                    Vector3 pos = new Vector3(side * (0.29f - 0.02f * j), 0.01f + 0.046f * j, 0f);
                    float r = 0.175f - 0.016f * j;
                    armor.Profile(Bronze, pos, 16,
                        (-0.04f, 0f, 0f, 0f),
                        (-0.038f, r, r, 0f),
                        (0.030f, r * 0.85f, r * 0.86f, 0f),
                        (0.090f, 0f, 0f, 0f));
                    armor.Profile(Gold, pos, 16,
                        (-0.04f, r, r, 0f),
                        (-0.024f, r + 0.008f, r + 0.008f, 0f),
                        (-0.010f, r * 0.96f, r * 0.96f, 0f));
                }
            }
            // Chest Surya medallion
            armor.Profile(Gold, new Vector3(0f, 0f, 0.195f), 10,
                (-0.16f, 0f, 0f, 0f), (-0.07f, 0.092f, 0.036f, 0f), (0.03f, 0f, 0f, 0f));
            armor.Profile(Ruby, new Vector3(0f, 0f, 0.222f), 8,
                (-0.13f, 0f, 0f, 0f), (-0.07f, 0.052f, 0.030f, 0f), (0.005f, 0f, 0f, 0f));
            armor.Attach(upperChest, "Kumbhakarna_Armor", mats);
        }

        private static Material CreateLitMat(string name, Color color, float metallic, float smoothness)
        {
            string path = MatFolder + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art/Characters", "Enemies");
            EnsureFolder("Assets/Art/Characters/Enemies", "Kumbhakarna");
            EnsureFolder(KumbhArtRoot, "Meshes");
            EnsureFolder(KumbhArtRoot, "Materials");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Enemies");
        }

        private static void EnsureFolder(string parent, string folder)
        {
            string path = parent + "/" + folder;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
