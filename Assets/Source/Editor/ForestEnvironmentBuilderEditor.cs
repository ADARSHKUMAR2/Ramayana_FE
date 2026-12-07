using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Source.Interaction;

namespace Source.Editor
{
    public static class ForestEnvironmentBuilderEditor
    {
        private const string ForestRoot = "Assets/Art/Environment/Forest";
        private const string DataPath = ForestRoot + "/Data/Forest3DData.bytes";
        private const string TexturesFolder = ForestRoot + "/Textures";
        private const string MaterialsFolder = ForestRoot + "/Materials";
        private const string MeshesFolder = ForestRoot + "/Meshes";
        private const string PrefabsEnvFolder = "Assets/Prefabs/Environment";
        private const string ForestPropsPrefabsFolder = PrefabsEnvFolder + "/Forest";

        private sealed class MeshSpec
        {
            public string Name;
            public string[] SubmeshNames;
            public Vector3[] Positions;
            public Vector3[] Normals;
            public Vector2[] UVs;
            public int[][] Submeshes;
        }

        private sealed class ScatterSpec
        {
            public int Type;
            public Vector3 Position;
            public float Yaw;
            public Vector3 Scale;
        }

        [MenuItem("Project Ayodhya/Build Dandakaranya Forest Environment")]
        public static void BuildDandakaranyaForest()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[Project Ayodhya] Missing Forest 3D data file at " + DataPath);
                return;
            }

            EnsureFolders();

            List<MeshSpec> meshes;
            List<ScatterSpec> trees;
            List<ScatterSpec> props;
            Vector3[] waypoints;

            using (FileStream fs = File.OpenRead(DataPath))
            using (BinaryReader reader = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(reader.ReadBytes(8));
                if (magic != "FORS3D01")
                {
                    Debug.LogError("[Project Ayodhya] Invalid Forest3DData magic header: " + magic);
                    return;
                }

                uint meshCount = reader.ReadUInt32();
                uint treeCount = reader.ReadUInt32();
                uint propCount = reader.ReadUInt32();

                meshes = new List<MeshSpec>((int)meshCount);
                for (uint i = 0; i < meshCount; i++)
                {
                    meshes.Add(ReadMeshSpec(reader));
                }

                trees = ReadScatterList(reader, (int)treeCount);
                props = ReadScatterList(reader, (int)propCount);

                int wpCount = reader.ReadUInt16();
                waypoints = new Vector3[wpCount];
                for (int i = 0; i < wpCount; i++)
                {
                    waypoints[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                }
            }

            Material[] materials = BuildForestMaterials();

            Mesh terrainMesh = SaveMeshAsset(meshes[0], MeshesFolder + "/Forest_Terrain.asset");
            Mesh waterfallMesh = SaveMeshAsset(meshes[1], MeshesFolder + "/Forest_WaterfallCliff.asset");
            Mesh bridgeMesh = SaveMeshAsset(meshes[2], MeshesFolder + "/Forest_MossyLogBridge.asset");
            Mesh shrineMesh = SaveMeshAsset(meshes[3], MeshesFolder + "/Forest_ShrineRuins.asset");

            Mesh banyanMesh = SaveMeshAsset(meshes[4], MeshesFolder + "/Forest_Tree_BanyanGiant.asset");
            Mesh salMesh = SaveMeshAsset(meshes[5], MeshesFolder + "/Forest_Tree_SalCanopy.asset");
            Mesh mossyMesh = SaveMeshAsset(meshes[6], MeshesFolder + "/Forest_Tree_MossyJungle.asset");
            Mesh treeFernMesh = SaveMeshAsset(meshes[7], MeshesFolder + "/Forest_Tree_TreeFern.asset");
            Mesh fernClusterMesh = SaveMeshAsset(meshes[8], MeshesFolder + "/Forest_FernCluster.asset");
            Mesh boulderMesh = SaveMeshAsset(meshes[9], MeshesFolder + "/Forest_MossyBoulder.asset");

            GameObject[] treePrefabs = new[]
            {
                BuildTreePrefab("Forest_Tree_BanyanGiant", banyanMesh, materials, 0.52f, 8.0f),
                BuildTreePrefab("Forest_Tree_SalCanopy", salMesh, materials, 0.34f, 10.0f),
                BuildTreePrefab("Forest_Tree_MossyJungle", mossyMesh, materials, 0.36f, 6.0f),
                BuildTreePrefab("Forest_Tree_TreeFern", treeFernMesh, materials, 0.16f, 4.0f),
            };

            GameObject[] propPrefabs = new[]
            {
                BuildMeshPropPrefab("Forest_FernCluster", fernClusterMesh, materials, false, 0f),
                BuildMeshPropPrefab("Forest_MossyBoulder", boulderMesh, materials, false, 0.85f),
            };

            GameObject waterfallPrefab = BuildMeshPropPrefab("Forest_WaterfallCliff", waterfallMesh, materials, true, 0f);
            GameObject bridgePrefab = BuildMeshPropPrefab("Forest_MossyLogBridge", bridgeMesh, materials, true, 0f);
            GameObject shrinePrefab = BuildMeshPropPrefab("Forest_ShrineRuins", shrineMesh, materials, true, 0f);

            GameObject forestPrefab = BuildUnifiedForestPrefab(
                terrainMesh,
                materials,
                waterfallPrefab,
                bridgePrefab,
                shrinePrefab,
                treePrefabs,
                propPrefabs,
                trees,
                props,
                waypoints);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = forestPrefab;
            EditorGUIUtility.PingObject(forestPrefab);
            Debug.Log("[Project Ayodhya] Built Dandakaranya Forest (" + trees.Count + " dense trees, " + props.Count + " rocks/ferns, " + waypoints.Length + " trail waypoints) at " + PrefabsEnvFolder + "/Dandakaranya_Forest.prefab");
        }

        [System.Serializable]
        private sealed class LightingSnapshot
        {
            public bool HadSunLight;
            public bool CreatedSunLight;
            public Vector3 SunEuler;
            public Color SunColor;
            public float SunIntensity;
            public LightShadows SunShadows;
            public UnityEngine.Rendering.AmbientMode AmbientMode;
            public Color AmbientSkyColor;
            public Color AmbientEquatorColor;
            public Color AmbientGroundColor;
            public bool FogEnabled;
            public FogMode FogMode;
            public Color FogColor;
            public float FogDensity;
        }

        private static string GetLightingSnapshotKey()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            string sceneId = string.IsNullOrEmpty(activeScene.path) ? activeScene.name : activeScene.path;
            return "ProjectAyodhya_ForestLightingBackup_" + sceneId;
        }

        private static Light FindExistingDirectionalLight()
        {
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    return lights[i];
                }
            }
            return null;
        }

        [MenuItem("Project Ayodhya/Apply Golden Forest Lighting & Mist")]
        public static void ApplyForestLightingAndMist()
        {
            Light sun = FindExistingDirectionalLight();
            bool createdSun = false;

            string snapshotKey = GetLightingSnapshotKey();
            if (!EditorPrefs.HasKey(snapshotKey))
            {
                LightingSnapshot backup = new LightingSnapshot
                {
                    HadSunLight = sun != null,
                    CreatedSunLight = sun == null,
                    SunEuler = sun != null ? sun.transform.rotation.eulerAngles : new Vector3(50f, -30f, 0f),
                    SunColor = sun != null ? sun.color : new Color(1.0f, 0.957f, 0.839f),
                    SunIntensity = sun != null ? sun.intensity : 1.0f,
                    SunShadows = sun != null ? sun.shadows : LightShadows.Soft,
                    AmbientMode = RenderSettings.ambientMode,
                    AmbientSkyColor = RenderSettings.ambientSkyColor,
                    AmbientEquatorColor = RenderSettings.ambientEquatorColor,
                    AmbientGroundColor = RenderSettings.ambientGroundColor,
                    FogEnabled = RenderSettings.fog,
                    FogMode = RenderSettings.fogMode,
                    FogColor = RenderSettings.fogColor,
                    FogDensity = RenderSettings.fogDensity
                };
                EditorPrefs.SetString(snapshotKey, EditorJsonUtility.ToJson(backup));
            }

            if (sun == null)
            {
                GameObject sunObj = new GameObject("Forest Sun Light");
                Undo.RegisterCreatedObjectUndo(sunObj, "Apply Golden Forest Lighting & Mist");
                sun = sunObj.AddComponent<Light>();
                sun.type = LightType.Directional;
                createdSun = true;
            }
            else
            {
                Undo.RecordObject(sun.transform, "Apply Golden Forest Lighting & Mist");
                Undo.RecordObject(sun, "Apply Golden Forest Lighting & Mist");
            }

            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(34f, 38f, 0f);
            sun.color = new Color(1.0f, 0.90f, 0.72f);
            sun.intensity = 2.0f;
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.54f, 0.72f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.50f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.22f, 0.14f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.84f, 0.74f);
            RenderSettings.fogDensity = 0.0085f;

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Project Ayodhya] Applied golden morning forest lighting & atmospheric valley mist to '" + sun.gameObject.name + "'" + (createdSun ? " (newly created)" : "") + ". Run 'Reset Forest Lighting & Mist' to revert.");
        }

        [MenuItem("Project Ayodhya/Reset Forest Lighting & Mist")]
        public static void ResetForestLightingAndMist()
        {
            string snapshotKey = GetLightingSnapshotKey();
            Light sun = FindExistingDirectionalLight();
            GameObject createdSunObj = GameObject.Find("Forest Sun Light");

            if (EditorPrefs.HasKey(snapshotKey))
            {
                LightingSnapshot backup = new LightingSnapshot();
                EditorJsonUtility.FromJsonOverwrite(EditorPrefs.GetString(snapshotKey), backup);

                if (backup.CreatedSunLight && createdSunObj != null)
                {
                    Undo.DestroyObjectImmediate(createdSunObj);
                }
                else if (sun != null)
                {
                    Undo.RecordObject(sun.transform, "Reset Forest Lighting & Mist");
                    Undo.RecordObject(sun, "Reset Forest Lighting & Mist");
                    sun.transform.rotation = Quaternion.Euler(backup.SunEuler);
                    sun.color = backup.SunColor;
                    sun.intensity = backup.SunIntensity;
                    sun.shadows = backup.SunShadows;
                }

                RenderSettings.ambientMode = backup.AmbientMode;
                RenderSettings.ambientSkyColor = backup.AmbientSkyColor;
                RenderSettings.ambientEquatorColor = backup.AmbientEquatorColor;
                RenderSettings.ambientGroundColor = backup.AmbientGroundColor;

                RenderSettings.fog = backup.FogEnabled;
                RenderSettings.fogMode = backup.FogMode;
                RenderSettings.fogColor = backup.FogColor;
                RenderSettings.fogDensity = backup.FogDensity;

                EditorPrefs.DeleteKey(snapshotKey);
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                Debug.Log("[Project Ayodhya] Restored previous scene lighting & mist settings.");
                return;
            }

            if (createdSunObj != null && createdSunObj.GetComponent<Light>() != null)
            {
                Undo.DestroyObjectImmediate(createdSunObj);
            }
            else if (sun != null)
            {
                Undo.RecordObject(sun.transform, "Reset Forest Lighting & Mist");
                Undo.RecordObject(sun, "Reset Forest Lighting & Mist");
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                sun.color = new Color(1.0f, 0.957f, 0.839f);
                sun.intensity = 1.0f;
                sun.shadows = LightShadows.Soft;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.fog = false;
            RenderSettings.fogDensity = 0.01f;

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Project Ayodhya] Reset scene lighting & fog to standard defaults.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "Art");
            EnsureFolder("Assets/Art", "Environment");
            EnsureFolder("Assets/Art/Environment", "Forest");
            EnsureFolder(ForestRoot, "Materials");
            EnsureFolder(ForestRoot, "Meshes");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Environment");
            EnsureFolder(PrefabsEnvFolder, "Forest");
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static string ReadString(BinaryReader reader)
        {
            int len = reader.ReadUInt16();
            return Encoding.UTF8.GetString(reader.ReadBytes(len));
        }

        private static MeshSpec ReadMeshSpec(BinaryReader reader)
        {
            MeshSpec spec = new MeshSpec();
            spec.Name = ReadString(reader);

            int subCount = reader.ReadUInt16();
            spec.SubmeshNames = new string[subCount];
            for (int i = 0; i < subCount; i++)
            {
                spec.SubmeshNames[i] = ReadString(reader);
            }

            int vertCount = (int)reader.ReadUInt32();
            spec.Positions = new Vector3[vertCount];
            spec.Normals = new Vector3[vertCount];
            spec.UVs = new Vector2[vertCount];

            for (int i = 0; i < vertCount; i++)
            {
                spec.Positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                spec.Normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                spec.UVs[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());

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
                int[] tris = new int[idxCount];
                for (int k = 0; k < idxCount; k++)
                {
                    tris[k] = (int)reader.ReadUInt32();
                }
                spec.Submeshes[s] = tris;
            }

            int boneCount = reader.ReadUInt16();
            for (int b = 0; b < boneCount; b++)
            {
                ReadString(reader);
                reader.ReadInt16();
                reader.ReadBytes((3 + 4 + 16) * 4);
            }

            return spec;
        }

        private static List<ScatterSpec> ReadScatterList(BinaryReader reader, int count)
        {
            List<ScatterSpec> list = new List<ScatterSpec>(count);
            for (int i = 0; i < count; i++)
            {
                list.Add(new ScatterSpec
                {
                    Type = reader.ReadUInt16(),
                    Position = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()),
                    Yaw = reader.ReadSingle(),
                    Scale = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()),
                });
            }
            return list;
        }

        private static Material[] BuildForestMaterials()
        {
            return new[]
            {
                CreateUrpMaterial("Forest_Terrain", TexturesFolder + "/Forest_TerrainAlbedo.png", 0.0f, 0.14f, false, false),
                CreateUrpMaterial("Forest_BarkMoss", TexturesFolder + "/Forest_BarkMoss.png", 0.0f, 0.16f, false, false),
                CreateUrpMaterial("Forest_Foliage", TexturesFolder + "/Forest_FoliageAtlas.png", 0.0f, 0.24f, true, false),
                CreateUrpMaterial("Forest_SandstoneRuins", TexturesFolder + "/Forest_SandstoneRuins.png", 0.0f, 0.22f, false, false),
                CreateUrpMaterial("Forest_Water", TexturesFolder + "/Forest_WaterfallWater.png", 0.05f, 0.85f, false, true),
            };
        }

        private static Material CreateUrpMaterial(
            string matName,
            string texturePath,
            float metallic,
            float smoothness,
            bool alphaCutoutDoubleSided,
            bool transparentWater)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            string assetPath = MaterialsFolder + "/" + matName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(material, assetPath);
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

            if (alphaCutoutDoubleSided)
            {
                if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
                if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 1f);
                if (material.HasProperty("_Cutoff")) material.SetFloat("_Cutoff", 0.40f);
                if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            else if (transparentWater)
            {
                if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
                if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
                if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
                if (material.HasProperty("_SrcBlend")) material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (material.HasProperty("_DstBlend")) material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (material.HasProperty("_ZWrite")) material.SetInt("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh SaveMeshAsset(MeshSpec spec, string assetPath)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            Mesh mesh = existing != null ? existing : new Mesh();
            mesh.Clear();
            mesh.name = spec.Name;
            mesh.vertices = spec.Positions;
            mesh.normals = spec.Normals;
            mesh.uv = spec.UVs;
            mesh.subMeshCount = spec.Submeshes.Length;
            for (int s = 0; s < spec.Submeshes.Length; s++)
            {
                mesh.SetTriangles(spec.Submeshes[s], s);
            }

            mesh.RecalculateBounds();
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            return mesh;
        }

        private static GameObject BuildTreePrefab(string treeName, Mesh mesh, Material[] materials, float trunkRadius, float trunkHeight)
        {
            GameObject go = new GameObject(treeName);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;

            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, trunkHeight * 0.45f, 0f);
            col.radius = trunkRadius;
            col.height = trunkHeight;

            string prefabPath = ForestPropsPrefabsFolder + "/" + treeName + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return saved;
        }

        private static GameObject BuildMeshPropPrefab(
            string propName,
            Mesh mesh,
            Material[] materials,
            bool addMeshCollider,
            float sphereColliderRadius)
        {
            GameObject go = new GameObject(propName);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;

            if (addMeshCollider)
            {
                MeshCollider mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
            }
            else if (sphereColliderRadius > 0.01f)
            {
                SphereCollider sc = go.AddComponent<SphereCollider>();
                sc.center = new Vector3(0f, 0.25f, 0f);
                sc.radius = sphereColliderRadius;
            }

            string prefabPath = ForestPropsPrefabsFolder + "/" + propName + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return saved;
        }

        private static GameObject BuildUnifiedForestPrefab(
            Mesh terrainMesh,
            Material[] materials,
            GameObject waterfallPrefab,
            GameObject bridgePrefab,
            GameObject shrinePrefab,
            GameObject[] treePrefabs,
            GameObject[] propPrefabs,
            List<ScatterSpec> trees,
            List<ScatterSpec> props,
            Vector3[] waypoints)
        {
            GameObject root = new GameObject("Dandakaranya_Forest");

            // 1. Sculpted Heightmap Terrain & Winding Earth Trail (`MeshCollider` exact walkable surface!)
            GameObject terrainObj = new GameObject("TerrainGround");
            terrainObj.transform.SetParent(root.transform, false);
            terrainObj.AddComponent<MeshFilter>().sharedMesh = terrainMesh;
            terrainObj.AddComponent<MeshRenderer>().sharedMaterials = materials;
            terrainObj.AddComponent<MeshCollider>().sharedMesh = terrainMesh;

            // 2. Hero Forest Landmarks (Waterfall + Pool, Mossy Log Bridge, Ancient Sandstone Shrine Ruins)
            GameObject landmarks = new GameObject("Landmarks");
            landmarks.transform.SetParent(root.transform, false);
            ((GameObject)PrefabUtility.InstantiatePrefab(waterfallPrefab)).transform.SetParent(landmarks.transform, false);
            ((GameObject)PrefabUtility.InstantiatePrefab(bridgePrefab)).transform.SetParent(landmarks.transform, false);
            ((GameObject)PrefabUtility.InstantiatePrefab(shrinePrefab)).transform.SetParent(landmarks.transform, false);

            // 3. Dense Scattered Canopy Trees (~620 instances flanking the trail & covering ridges)
            GameObject canopyRoot = new GameObject("DenseForestCanopy");
            canopyRoot.transform.SetParent(root.transform, false);
            for (int i = 0; i < trees.Count; i++)
            {
                ScatterSpec t = trees[i];
                GameObject src = treePrefabs[Mathf.Clamp(t.Type, 0, treePrefabs.Length - 1)];
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                inst.name = src.name + "_" + i;
                inst.transform.SetParent(canopyRoot.transform, false);
                inst.transform.localPosition = t.Position;
                inst.transform.localRotation = Quaternion.Euler(0f, t.Yaw, 0f);
                inst.transform.localScale = t.Scale;
            }

            // 4. Trail-Border Ferns & Mossy Rocks
            GameObject propsRoot = new GameObject("TrailEdgeDetails");
            propsRoot.transform.SetParent(root.transform, false);
            for (int i = 0; i < props.Count; i++)
            {
                ScatterSpec p = props[i];
                GameObject src = propPrefabs[Mathf.Clamp(p.Type, 0, propPrefabs.Length - 1)];
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                inst.name = src.name + "_" + i;
                inst.transform.SetParent(propsRoot.transform, false);
                inst.transform.localPosition = p.Position;
                inst.transform.localRotation = Quaternion.Euler(0f, p.Yaw, 0f);
                inst.transform.localScale = p.Scale;
            }

            // 5. Walkable Winding Trail Waypoints (`ForestTrailPath`)
            GameObject trailObj = new GameObject("TrailWaypoints");
            trailObj.transform.SetParent(root.transform, false);
            ForestTrailPath trailPath = trailObj.AddComponent<ForestTrailPath>();
            trailPath.SetWaypoints(waypoints);
            EditorUtility.SetDirty(trailPath);

            // 6. Player Trailhead Spawn Anchor Marker
            GameObject spawnAnchor = new GameObject("PlayerTrailheadSpawn");
            spawnAnchor.transform.SetParent(root.transform, false);
            spawnAnchor.transform.localPosition = new Vector3(0f, 0.35f, -60f);

            string prefabPath = PrefabsEnvFolder + "/Dandakaranya_Forest.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }
    }
}
