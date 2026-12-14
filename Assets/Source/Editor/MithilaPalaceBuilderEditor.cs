using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Source.Editor
{
    public static class MithilaPalaceBuilderEditor
    {
        private const string PalaceRoot = "Assets/Art/Environment/MithilaPalace";
        private const string DataPath = PalaceRoot + "/Data/MithilaPalace3DData.bytes";
        private const string TexturesFolder = PalaceRoot + "/Textures";
        private const string MaterialsFolder = PalaceRoot + "/Materials";
        private const string MeshesFolder = PalaceRoot + "/Meshes";
        private const string PrefabsFolder = "Assets/Prefabs/Environment";

        private sealed class MeshSpec
        {
            public string Name;
            public string[] SubmeshNames;
            public Vector3[] Positions;
            public Vector3[] Normals;
            public Vector2[] UVs;
            public int[][] Submeshes;
        }

        private sealed class ColliderSpec
        {
            public string Name;
            public Vector3 Center;
            public Vector3 Size;
        }

        [MenuItem("Project Ayodhya/Build Mithila Palace Prefab")]
        public static void BuildMithilaPalace()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[Project Ayodhya] Missing MithilaPalace3DData at " + DataPath);
                return;
            }

            EnsureFolders();

            List<MeshSpec> meshes;
            List<ColliderSpec> colliders;

            using (FileStream fs = File.OpenRead(DataPath))
            using (BinaryReader reader = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(reader.ReadBytes(8));
                if (magic != "AYOD3D01")
                {
                    Debug.LogError("[Project Ayodhya] Invalid MithilaPalace3DData magic: " + magic);
                    return;
                }

                int meshCount = reader.ReadUInt16();
                meshes = new List<MeshSpec>(meshCount);
                for (int i = 0; i < meshCount; i++) meshes.Add(ReadMeshSpec(reader));

                int colCount = (int)reader.ReadUInt32();
                colliders = new List<ColliderSpec>(colCount);
                for (int i = 0; i < colCount; i++)
                {
                    colliders.Add(new ColliderSpec
                    {
                        Name = ReadString(reader),
                        Center = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()),
                        Size = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()),
                    });
                }
            }

            Material[] materials = BuildMaterials();
            Mesh structMesh = SaveMeshAsset(meshes[0], MeshesFolder + "/MithilaPalace_Structure.asset");
            BuildPinakaPrefab(meshes, materials);
            GameObject palacePrefab = BuildPalacePrefab(structMesh, materials, colliders);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Project Ayodhya] Built Mithila_Palace.prefab & Mithila_PinakaBow.prefab successfully.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art/Environment", "MithilaPalace");
            EnsureFolder(PalaceRoot, "Materials");
            EnsureFolder(PalaceRoot, "Meshes");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Environment");
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full)) AssetDatabase.CreateFolder(parent, folderName);
        }

        private static Material[] BuildMaterials()
        {
            return new[]
            {
                CreateLitMaterial("Mithila_IvoryMarble", TexturesFolder + "/Mithila_IvoryMarble.png", 0.02f, 0.22f),
                CreateLitMaterial("Mithila_CheckeredFloor", TexturesFolder + "/Mithila_CheckeredFloor.png", 0.02f, 0.34f),
                CreateLitMaterial("Mithila_SandstoneCarved", TexturesFolder + "/Mithila_SandstoneCarved.png", 0.0f, 0.16f),
                CreateLitMaterial("Mithila_TerracottaTrim", TexturesFolder + "/Mithila_TerracottaTrim.png", 0.0f, 0.14f),
                CreateLitMaterial("Mithila_EmeraldTrim", TexturesFolder + "/Mithila_EmeraldTrim.png", 0.04f, 0.28f),
                CreateLitMaterial("Mithila_GoldBrass", TexturesFolder + "/Mithila_GoldBrass.png", 0.80f, 0.65f),
                CreateLitMaterial("Mithila_JaliSaffron", TexturesFolder + "/Mithila_JaliSaffron.png", 0.0f, 0.12f),
            };
        }

        private static Material CreateLitMaterial(string matName, string texturePath, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string matPath = MaterialsFolder + "/" + matName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (material == null)
            {
                material = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(material, matPath);
            }

            material.shader = shader;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex != null)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", tex);
                material.mainTexture = tex;
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            material.color = Color.white;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh SaveMeshAsset(MeshSpec spec, string assetPath)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            Mesh mesh = existing != null ? existing : new Mesh();
            mesh.Clear();
            mesh.name = spec.Name;
            mesh.indexFormat = spec.Positions.Length > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = spec.Positions;
            mesh.normals = spec.Normals;
            mesh.uv = spec.UVs;
            mesh.subMeshCount = spec.Submeshes.Length;
            for (int s = 0; s < spec.Submeshes.Length; s++) mesh.SetTriangles(spec.Submeshes[s], s);
            mesh.RecalculateBounds();
            if (existing == null) AssetDatabase.CreateAsset(mesh, assetPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void BuildPinakaPrefab(List<MeshSpec> meshes, Material[] materials)
        {
            GameObject root = new GameObject("Mithila_PinakaBow");
            if (meshes.Count >= 5)
            {
                CreatePinakaPart(root.transform, "Pinaka_LeftLimb",
                    SaveMeshAsset(meshes[2], MeshesFolder + "/Mithila_PinakaBow_Left.asset"), materials);
                CreatePinakaPart(root.transform, "Pinaka_RightLimb",
                    SaveMeshAsset(meshes[3], MeshesFolder + "/Mithila_PinakaBow_Right.asset"), materials);
                CreatePinakaPart(root.transform, "Pinaka_Bowstring",
                    SaveMeshAsset(meshes[4], MeshesFolder + "/Mithila_PinakaBow_String.asset"), materials);
            }
            else if (meshes.Count >= 2)
            {
                CreatePinakaPart(root.transform, "Pinaka_Whole",
                    SaveMeshAsset(meshes[1], MeshesFolder + "/Mithila_PinakaBow.asset"), materials);
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabsFolder + "/Mithila_PinakaBow.prefab");
            Object.DestroyImmediate(root);
        }

        private static void CreatePinakaPart(Transform parent, string name, Mesh mesh, Material[] materials)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent, false);
            MeshFilter mf = part.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = part.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
        }

        private static GameObject BuildPalacePrefab(Mesh structMesh, Material[] materials, List<ColliderSpec> colliders)
        {
            GameObject root = new GameObject("Mithila_Palace");
            MeshFilter mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = structMesh;
            MeshRenderer mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;

            GameObject colsRoot = new GameObject("MithilaPalace_Colliders");
            colsRoot.transform.SetParent(root.transform, false);
            for (int i = 0; i < colliders.Count; i++)
            {
                ColliderSpec c = colliders[i];
                GameObject colObj = new GameObject(c.Name);
                colObj.transform.SetParent(colsRoot.transform, false);
                colObj.transform.localPosition = c.Center;
                BoxCollider bc = colObj.AddComponent<BoxCollider>();
                bc.size = c.Size;
            }

            // Warm interior brass lantern lights along the central colonnade & Swayamvara Dais
            CreateWarmLanternLight(root.transform, "ColonnadeLight_1", new Vector3(0f, 5.2f, -13f), 14f, 6.5f);
            CreateWarmLanternLight(root.transform, "ColonnadeLight_2", new Vector3(0f, 5.2f, -9f), 14f, 6.5f);
            CreateWarmLanternLight(root.transform, "ColonnadeLight_3", new Vector3(0f, 5.2f, -5f), 14f, 6.5f);
            CreateWarmLanternLight(root.transform, "SwayamvaraDaisLight", new Vector3(0f, 5.0f, 9.5f), 18f, 8.5f);
            CreateWarmLanternLight(root.transform, "SitaPavilionLight", new Vector3(0f, 4.2f, 19.5f), 14f, 6.0f);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsFolder + "/Mithila_Palace.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void CreateWarmLanternLight(Transform parent, string name, Vector3 pos, float range, float intensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.82f, 0.48f, 1f);
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        private static string ReadString(BinaryReader reader)
        {
            int len = reader.ReadUInt16();
            byte[] bytes = reader.ReadBytes(len);
            return Encoding.UTF8.GetString(bytes);
        }

        private static MeshSpec ReadMeshSpec(BinaryReader reader)
        {
            MeshSpec spec = new MeshSpec { Name = ReadString(reader) };
            int subCount = reader.ReadUInt16();
            spec.SubmeshNames = new string[subCount];
            for (int s = 0; s < subCount; s++) spec.SubmeshNames[s] = ReadString(reader);

            int vertCount = (int)reader.ReadUInt32();
            spec.Positions = new Vector3[vertCount];
            spec.Normals = new Vector3[vertCount];
            spec.UVs = new Vector2[vertCount];

            for (int v = 0; v < vertCount; v++)
            {
                spec.Positions[v] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                spec.Normals[v] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                spec.UVs[v] = new Vector2(reader.ReadSingle(), reader.ReadSingle());

                int wCount = reader.ReadByte();
                for (int k = 0; k < wCount; k++)
                {
                    reader.ReadUInt16();
                    reader.ReadSingle();
                }
            }

            spec.Submeshes = new int[subCount][];
            for (int s = 0; s < subCount; s++)
            {
                int idxCount = (int)reader.ReadUInt32();
                spec.Submeshes[s] = new int[idxCount];
                for (int k = 0; k < idxCount; k++) spec.Submeshes[s][k] = (int)reader.ReadUInt32();
            }

            int boneCount = reader.ReadUInt16();
            for (int b = 0; b < boneCount; b++)
            {
                ReadString(reader);
                reader.ReadInt16();
                reader.ReadBytes(23 * 4);
            }
            return spec;
        }
    }
}
