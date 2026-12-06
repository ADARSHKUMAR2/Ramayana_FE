using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Source.Interaction;

namespace Source.Editor
{
    public static class AyodhyaPalaceBuilderEditor
    {
        private const string PalaceRoot = "Assets/Art/Environment/AyodhyaPalace";
        private const string DataPath = PalaceRoot + "/Data/Palace3DData.bytes";
        private const string TexturesFolder = PalaceRoot + "/Textures";
        private const string MaterialsFolder = PalaceRoot + "/Materials";
        private const string MeshesFolder = PalaceRoot + "/Meshes";
        private const string PrefabsFolder = "Assets/Prefabs/Environment";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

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

        [MenuItem("Project Ayodhya/Build Ayodhya Palace Prefab")]
        public static void BuildAyodhyaPalace()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[Project Ayodhya] Missing Palace 3D data at " + DataPath);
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
                    Debug.LogError("[Project Ayodhya] Invalid Palace3DData magic header: " + magic);
                    return;
                }

                int meshCount = reader.ReadUInt16();
                meshes = new List<MeshSpec>(meshCount);
                for (int i = 0; i < meshCount; i++)
                {
                    meshes.Add(ReadMeshSpec(reader));
                }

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

            Material[] materials = BuildPalaceMaterials();

            Mesh structMesh = SaveMeshAsset(meshes[0], MeshesFolder + "/AyodhyaPalace_Structure.asset");
            Mesh doorLeftMesh = SaveMeshAsset(meshes[1], MeshesFolder + "/Palace_DoorLeft.asset");
            Mesh doorRightMesh = SaveMeshAsset(meshes[2], MeshesFolder + "/Palace_DoorRight.asset");
            Mesh throneMesh = SaveMeshAsset(meshes[3], MeshesFolder + "/Palace_Throne.asset");
            Mesh propsMesh = SaveMeshAsset(meshes[4], MeshesFolder + "/AyodhyaPalace_Props.asset");
            Mesh npcsMesh = SaveMeshAsset(meshes[5], MeshesFolder + "/AyodhyaPalace_StaticNPCs.asset");

            GameObject gatePrefab = BuildGiantGatePrefab(doorLeftMesh, doorRightMesh, materials);
            GameObject thronePrefab = BuildThronePrefab(throneMesh, materials);
            GameObject palacePrefab = BuildFullPalacePrefab(
                structMesh, propsMesh, npcsMesh,
                materials, gatePrefab, thronePrefab, colliders);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = palacePrefab;
            EditorGUIUtility.PingObject(palacePrefab);
            Debug.Log("[Project Ayodhya] Built Ayodhya Palace (Courtyard, Giant Gate, 5 Rooms, Golden Throne, Static NPCs) at " + PrefabsFolder + "/Ayodhya_Palace.prefab");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art/Environment", "AyodhyaPalace");
            EnsureFolder(PalaceRoot, "Materials");
            EnsureFolder(PalaceRoot, "Meshes");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Environment");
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

            // Skip bone array (static architecture/props)
            int boneCount = reader.ReadUInt16();
            for (int b = 0; b < boneCount; b++)
            {
                ReadString(reader);
                reader.ReadInt16();
                reader.ReadBytes(23 * 4);
            }

            return spec;
        }

        private static Material[] BuildPalaceMaterials()
        {
            return new[]
            {
                CreateUrpLitMaterial("Palace_Sandstone", TexturesFolder + "/Palace_Sandstone.png", 0.0f, 0.25f),
                CreateUrpLitMaterial("Palace_Marble", TexturesFolder + "/Palace_Marble.png", 0.05f, 0.62f),
                CreateUrpLitMaterial("Palace_WoodDoor", TexturesFolder + "/Palace_WoodDoor.png", 0.18f, 0.35f),
                CreateUrpLitMaterial("Palace_Gold", TexturesFolder + "/Palace_Gold.png", 0.82f, 0.72f),
                CreateUrpLitMaterial("Palace_CrimsonCarpet", TexturesFolder + "/Palace_CrimsonCarpet.png", 0.0f, 0.20f),
                CreateUrpLitMaterial("Palace_WaterFountain", TexturesFolder + "/Palace_WaterFountain.png", 0.10f, 0.88f),
                CreateUrpLitMaterial("Palace_PropsNPC", TexturesFolder + "/Palace_PropsNPC.png", 0.05f, 0.40f),
            };
        }

        private static Material CreateUrpLitMaterial(string matName, string texturePath, float metallic, float smoothness)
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

        private static GameObject BuildGiantGatePrefab(Mesh doorLeftMesh, Mesh doorRightMesh, Material[] materials)
        {
            GameObject gateRoot = new GameObject("Ayodhya_GiantGate");

            GameObject leftPivot = new GameObject("LeftDoorPivot");
            leftPivot.transform.SetParent(gateRoot.transform, false);
            leftPivot.transform.localPosition = new Vector3(-2.15f, 0f, 0f);
            AddStaticMesh(leftPivot, doorLeftMesh, materials, true);

            GameObject rightPivot = new GameObject("RightDoorPivot");
            rightPivot.transform.SetParent(gateRoot.transform, false);
            rightPivot.transform.localPosition = new Vector3(2.15f, 0f, 0f);
            AddStaticMesh(rightPivot, doorRightMesh, materials, true);

            BoxCollider trigger = gateRoot.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 2.5f, 0f);
            trigger.size = new Vector3(5.4f, 5.0f, 7.0f);

            PalaceGateController gateController = gateRoot.AddComponent<PalaceGateController>();
            SerializedObject gateSo = new SerializedObject(gateController);
            gateSo.FindProperty("_leftDoorPivot").objectReferenceValue = leftPivot.transform;
            gateSo.FindProperty("_rightDoorPivot").objectReferenceValue = rightPivot.transform;
            gateSo.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = PrefabsFolder + "/Ayodhya_GiantGate.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(gateRoot, prefabPath);
            Object.DestroyImmediate(gateRoot);
            return saved;
        }

        private static GameObject BuildThronePrefab(Mesh throneMesh, Material[] materials)
        {
            GameObject throneRoot = new GameObject("Ayodhya_Throne");
            AddStaticMesh(throneRoot, throneMesh, materials, true);

            GameObject sitAnchor = new GameObject("SitAnchor");
            sitAnchor.transform.SetParent(throneRoot.transform, false);
            sitAnchor.transform.localPosition = new Vector3(0f, 0.68f, -0.05f);
            sitAnchor.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            GameObject dismountPoint = new GameObject("DismountPoint");
            dismountPoint.transform.SetParent(throneRoot.transform, false);
            dismountPoint.transform.localPosition = new Vector3(0f, -0.75f, -3.6f);
            dismountPoint.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            BoxCollider sitTrigger = throneRoot.AddComponent<BoxCollider>();
            sitTrigger.isTrigger = true;
            sitTrigger.center = new Vector3(0f, 0.8f, -1.6f);
            sitTrigger.size = new Vector3(4.2f, 2.6f, 3.8f);

            ThroneSeatController throneSeat = throneRoot.AddComponent<ThroneSeatController>();
            SerializedObject seatSo = new SerializedObject(throneSeat);
            seatSo.FindProperty("_sitAnchor").objectReferenceValue = sitAnchor.transform;
            seatSo.FindProperty("_dismountPoint").objectReferenceValue = dismountPoint.transform;
            seatSo.FindProperty("_inputActions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            seatSo.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = PrefabsFolder + "/Ayodhya_Throne.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(throneRoot, prefabPath);
            Object.DestroyImmediate(throneRoot);
            return saved;
        }

        private static GameObject BuildFullPalacePrefab(
            Mesh structMesh,
            Mesh propsMesh,
            Mesh npcsMesh,
            Material[] materials,
            GameObject gatePrefab,
            GameObject thronePrefab,
            List<ColliderSpec> colliders)
        {
            GameObject palaceRoot = new GameObject("Ayodhya_Palace");

            GameObject structureObj = new GameObject("Palace_Structure");
            structureObj.transform.SetParent(palaceRoot.transform, false);
            AddStaticMesh(structureObj, structMesh, materials, false);

            GameObject propsObj = new GameObject("Palace_Props");
            propsObj.transform.SetParent(palaceRoot.transform, false);
            AddStaticMesh(propsObj, propsMesh, materials, false);

            GameObject npcsObj = new GameObject("Palace_StaticNPCs");
            npcsObj.transform.SetParent(palaceRoot.transform, false);
            AddStaticMesh(npcsObj, npcsMesh, materials, false);

            // Separate Giant Entry Gate
            GameObject gateInstance = (GameObject)PrefabUtility.InstantiatePrefab(gatePrefab);
            gateInstance.name = "Ayodhya_GiantGate";
            gateInstance.transform.SetParent(palaceRoot.transform, false);
            gateInstance.transform.localPosition = new Vector3(0f, 1.20f, -21.0f);

            // Separate Golden Lion Throne
            GameObject throneInstance = (GameObject)PrefabUtility.InstantiatePrefab(thronePrefab);
            throneInstance.name = "Ayodhya_Throne";
            throneInstance.transform.SetParent(palaceRoot.transform, false);
            throneInstance.transform.localPosition = new Vector3(0f, 1.95f, 23.4f);

            // Walkable Floors, Steps, Walls, & Prop Colliders
            GameObject colliderGroup = new GameObject("Palace_Colliders");
            colliderGroup.transform.SetParent(palaceRoot.transform, false);
            foreach (ColliderSpec spec in colliders)
            {
                GameObject colObj = new GameObject(spec.Name);
                colObj.transform.SetParent(colliderGroup.transform, false);
                colObj.transform.localPosition = spec.Center;
                BoxCollider box = colObj.AddComponent<BoxCollider>();
                box.size = spec.Size;
            }

            // Warm Architectural Point Lights for Courtyard, Throne Room, and Wing Rooms
            GameObject lightsGroup = new GameObject("Palace_Lights");
            lightsGroup.transform.SetParent(palaceRoot.transform, false);
            CreateWarmLight(lightsGroup.transform, "Light_GatePortico", new Vector3(0f, 6.2f, -23.5f), 16f, 2.2f);
            CreateWarmLight(lightsGroup.transform, "Light_CourtyardFountain", new Vector3(0f, 6.5f, -5.0f), 22f, 2.5f);
            CreateWarmLight(lightsGroup.transform, "Light_ThroneRoom", new Vector3(0f, 8.0f, 18.0f), 24f, 3.2f);
            CreateWarmLight(lightsGroup.transform, "Light_CouncilChamber", new Vector3(20.5f, 5.2f, -4.0f), 16f, 2.2f);
            CreateWarmLight(lightsGroup.transform, "Light_Armory", new Vector3(-20.5f, 5.2f, -4.0f), 16f, 2.2f);
            CreateWarmLight(lightsGroup.transform, "Light_RoyalQuarters", new Vector3(-18.0f, 5.2f, 15.0f), 16f, 2.0f);
            CreateWarmLight(lightsGroup.transform, "Light_PujaShrine", new Vector3(18.0f, 5.2f, 15.0f), 16f, 2.4f);

            string prefabPath = PrefabsFolder + "/Ayodhya_Palace.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(palaceRoot, prefabPath);
            Object.DestroyImmediate(palaceRoot);
            return saved;
        }

        private static void AddStaticMesh(GameObject target, Mesh mesh, Material[] materials, bool addBoxCollider)
        {
            target.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = target.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            if (addBoxCollider)
            {
                target.AddComponent<BoxCollider>();
            }
        }

        private static void CreateWarmLight(Transform parent, string name, Vector3 localPos, float range, float intensity)
        {
            GameObject lightObj = new GameObject(name);
            lightObj.transform.SetParent(parent, false);
            lightObj.transform.localPosition = localPos;
            Light lightComp = lightObj.AddComponent<Light>();
            lightComp.type = LightType.Point;
            lightComp.color = new Color(1.0f, 0.84f, 0.56f);
            lightComp.range = range;
            lightComp.intensity = intensity;
            lightComp.shadows = LightShadows.None;
        }
    }
}
