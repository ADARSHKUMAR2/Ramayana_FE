using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Source.Editor
{
    public static class Chapter1NPCBuilderEditor
    {
        private const string DataPath = "Assets/Art/Characters/Chapter1NPCs/Data/Ch1NPCs3DData.bytes";
        private const string TexturesFolder = "Assets/Art/Characters/Chapter1NPCs/Textures";
        private const string MaterialsFolder = "Assets/Art/Characters/Chapter1NPCs/Materials";
        private const string MeshesFolder = "Assets/Art/Characters/Chapter1NPCs/Meshes";
        private const string AnimationsFolder = "Assets/Art/Characters/Chapter1NPCs/Animations";
        private const string PrefabsFolder = "Assets/Prefabs/Characters";

        private sealed class BoneSpec
        {
            public string Name;
            public int Parent;
            public Vector3 LocalPos;
            public Quaternion LocalRot;
            public Matrix4x4 InvBindPose;
        }

        private sealed class MeshSpec
        {
            public string Name;
            public string[] SubmeshNames;
            public Vector3[] Positions;
            public Vector3[] Normals;
            public Vector2[] UVs;
            public BoneWeight[] Weights;
            public int[][] Submeshes;
            public BoneSpec[] Bones;
        }

        private sealed class AnimSpec
        {
            public string Name;
            public float Duration;
            public bool Loop;
            public float[] Times;
            public Dictionary<string, Quaternion[]> RotTracks;
            public Dictionary<string, Vector3[]> PosTracks;
        }

        private sealed class NpcEntrySpec
        {
            public MeshSpec CharacterMesh;
            public MeshSpec StaffMesh;
            public AnimSpec IdleAnim;
        }

        private struct NpcConfig
        {
            public string Key;
            public string PrefabName;
            public string StaffChildName;
            public bool StaffInRightHand;
            public Vector3 StaffLocalEuler;
            public float RobeSmoothness;
        }

        private static readonly NpcConfig[] Configs =
        {
            new NpcConfig
            {
                Key = "Dasharatha",
                PrefabName = "KingDasharatha_Character",
                StaffChildName = null,
                StaffInRightHand = false,
                StaffLocalEuler = Vector3.zero,
                RobeSmoothness = 0.42f,
            },
            new NpcConfig
            {
                Key = "Vashishtha",
                PrefabName = "GuruVashishtha_Character",
                StaffChildName = "Vashishtha_Staff",
                StaffInRightHand = false,
                StaffLocalEuler = new Vector3(82f, 0f, -10f),
                RobeSmoothness = 0.28f,
            },
            new NpcConfig
            {
                Key = "Vishvamitra",
                PrefabName = "SageVishvamitra_Character",
                StaffChildName = "Vishvamitra_Staff",
                StaffInRightHand = true,
                StaffLocalEuler = new Vector3(84f, 0f, 10f),
                RobeSmoothness = 0.30f,
            },
        };

        [MenuItem("Project Ayodhya/Build Chapter 1 NPCs (Dasharatha, Vashishtha, Vishvamitra)")]
        public static void BuildChapter1NPCs()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[Project Ayodhya] Missing Chapter 1 NPC binary at " + DataPath);
                return;
            }

            EnsureFolders();

            List<NpcEntrySpec> entries;
            using (FileStream fs = File.OpenRead(DataPath))
            using (BinaryReader reader = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(reader.ReadBytes(8));
                if (magic != "CH1N3D01")
                {
                    Debug.LogError("[Project Ayodhya] Invalid Ch1NPCs3DData magic header: " + magic);
                    return;
                }

                int entryCount = reader.ReadUInt16();
                entries = new List<NpcEntrySpec>(entryCount);
                for (int i = 0; i < entryCount; i++)
                {
                    MeshSpec charSpec = ReadMeshSpec(reader);
                    bool hasStaff = reader.ReadByte() != 0;
                    MeshSpec staffSpec = hasStaff ? ReadMeshSpec(reader) : null;
                    AnimSpec animSpec = ReadAnimSpec(reader);
                    entries.Add(new NpcEntrySpec
                    {
                        CharacterMesh = charSpec,
                        StaffMesh = staffSpec,
                        IdleAnim = animSpec,
                    });
                }
            }

            Material ornamentsStaffMat = CreateUrpLitMaterial(
                "Ch1NPC_OrnamentsStaff",
                TexturesFolder + "/Ch1NPC_OrnamentsStaff.png",
                0.28f,
                0.52f);

            int count = Mathf.Min(entries.Count, Configs.Length);
            for (int i = 0; i < count; i++)
            {
                BuildSingleNpcPrefab(Configs[i], entries[i], ornamentsStaffMat);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Project Ayodhya] Built Chapter 1 NPCs: KingDasharatha_Character, GuruVashishtha_Character, SageVishvamitra_Character.");
        }

        private static void BuildSingleNpcPrefab(NpcConfig cfg, NpcEntrySpec entry, Material ornamentsStaffMat)
        {
            Material[] mats =
            {
                CreateUrpLitMaterial(cfg.Key + "_Skin", TexturesFolder + "/" + cfg.Key + "_Skin.png", 0.0f, 0.34f),
                CreateUrpLitMaterial(cfg.Key + "_HairBeard", TexturesFolder + "/" + cfg.Key + "_HairBeard.png", 0.0f, 0.26f),
                CreateUrpLitMaterial(cfg.Key + "_Robes", TexturesFolder + "/" + cfg.Key + "_Robes.png", 0.04f, cfg.RobeSmoothness),
                ornamentsStaffMat,
            };

            Mesh charMesh = SaveMeshAsset(entry.CharacterMesh, MeshesFolder + "/" + cfg.Key + "_Mesh.asset");
            Mesh staffMesh = entry.StaffMesh != null
                ? SaveMeshAsset(entry.StaffMesh, MeshesFolder + "/" + cfg.Key + "Staff_Mesh.asset")
                : null;

            AnimationClip idleClip = SaveAnimationClip(entry.IdleAnim);
            AnimatorController controller = BuildIdleController(cfg.Key + "_Controller", idleClip);

            GameObject root = new GameObject(cfg.PrefabName);
            Transform[] boneTransforms = InstantiateBoneHierarchy(root.transform, entry.CharacterMesh.Bones);

            GameObject bodyGo = new GameObject(cfg.Key + "_Body");
            bodyGo.transform.SetParent(root.transform, false);
            SkinnedMeshRenderer smr = bodyGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = charMesh;
            smr.sharedMaterials = mats;
            smr.bones = boneTransforms;
            smr.rootBone = FindBone(boneTransforms, "Hips") ?? boneTransforms[0];
            smr.updateWhenOffscreen = true;

            if (staffMesh != null && !string.IsNullOrEmpty(cfg.StaffChildName))
            {
                string socketName = cfg.StaffInRightHand ? "RightHandSocket" : "LeftHandSocket";
                Transform socket = FindBone(boneTransforms, socketName);
                if (socket != null)
                {
                    GameObject staffGo = new GameObject(cfg.StaffChildName);
                    staffGo.transform.SetParent(socket, false);
                    staffGo.transform.localPosition = Vector3.zero;
                    staffGo.transform.localRotation = Quaternion.Euler(cfg.StaffLocalEuler);

                    MeshFilter mf = staffGo.AddComponent<MeshFilter>();
                    mf.sharedMesh = staffMesh;
                    MeshRenderer mr = staffGo.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = ornamentsStaffMat;
                }
            }

            Avatar avatar = AvatarBuilder.BuildGenericAvatar(root, "");
            avatar.name = cfg.Key + "_Avatar";
            string avatarPath = AnimationsFolder + "/" + cfg.Key + "_Avatar.asset";
            Avatar existingAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(avatarPath);
            if (existingAvatar != null)
            {
                AssetDatabase.DeleteAsset(avatarPath);
            }
            AssetDatabase.CreateAsset(avatar, avatarPath);

            Animator animator = root.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            string prefabPath = PrefabsFolder + "/" + cfg.PrefabName + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }

        private static AnimationClip SaveAnimationClip(AnimSpec spec)
        {
            string clipPath = AnimationsFolder + "/" + spec.Name + ".anim";
            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            AnimationClip clip = existing != null ? existing : new AnimationClip();
            clip.ClearCurves();
            clip.name = spec.Name;
            clip.frameRate = 30f;

            foreach (KeyValuePair<string, Quaternion[]> kv in spec.RotTracks)
            {
                AnimationCurve cx = new AnimationCurve();
                AnimationCurve cy = new AnimationCurve();
                AnimationCurve cz = new AnimationCurve();
                AnimationCurve cw = new AnimationCurve();
                Quaternion[] qs = kv.Value;
                for (int i = 0; i < spec.Times.Length; i++)
                {
                    float t = spec.Times[i];
                    cx.AddKey(t, qs[i].x);
                    cy.AddKey(t, qs[i].y);
                    cz.AddKey(t, qs[i].z);
                    cw.AddKey(t, qs[i].w);
                }

                clip.SetCurve(kv.Key, typeof(Transform), "localRotation.x", cx);
                clip.SetCurve(kv.Key, typeof(Transform), "localRotation.y", cy);
                clip.SetCurve(kv.Key, typeof(Transform), "localRotation.z", cz);
                clip.SetCurve(kv.Key, typeof(Transform), "localRotation.w", cw);
            }

            foreach (KeyValuePair<string, Vector3[]> kv in spec.PosTracks)
            {
                AnimationCurve px = new AnimationCurve();
                AnimationCurve py = new AnimationCurve();
                AnimationCurve pz = new AnimationCurve();
                Vector3[] ps = kv.Value;
                for (int i = 0; i < spec.Times.Length; i++)
                {
                    float t = spec.Times[i];
                    px.AddKey(t, ps[i].x);
                    py.AddKey(t, ps[i].y);
                    pz.AddKey(t, ps[i].z);
                }

                clip.SetCurve(kv.Key, typeof(Transform), "localPosition.x", px);
                clip.SetCurve(kv.Key, typeof(Transform), "localPosition.y", py);
                clip.SetCurve(kv.Key, typeof(Transform), "localPosition.z", pz);
            }

            clip.EnsureQuaternionContinuity();
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = spec.Loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (existing == null)
            {
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            else
            {
                EditorUtility.SetDirty(clip);
            }

            return clip;
        }

        private static AnimatorController BuildIdleController(string controllerName, AnimationClip idleClip)
        {
            string controllerPath = AnimationsFolder + "/" + controllerName + ".controller";
            if (File.Exists(controllerPath))
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState state = sm.AddState(idleClip.name);
            state.motion = idleClip;
            sm.defaultState = state;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Transform FindBone(Transform[] bones, string boneName)
        {
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i].name == boneName) return bones[i];
            }
            return null;
        }

        private static Transform[] InstantiateBoneHierarchy(Transform parent, BoneSpec[] bones)
        {
            Transform[] transforms = new Transform[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                GameObject go = new GameObject(bones[i].Name);
                Transform t = go.transform;
                Transform p = bones[i].Parent >= 0 ? transforms[bones[i].Parent] : parent;
                t.SetParent(p, false);
                t.localPosition = bones[i].LocalPos;
                t.localRotation = bones[i].LocalRot;
                t.localScale = Vector3.one;
                transforms[i] = t;
            }
            return transforms;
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
            mesh.vertices = spec.Positions;
            mesh.normals = spec.Normals;
            mesh.uv = spec.UVs;
            mesh.subMeshCount = spec.Submeshes.Length;
            for (int s = 0; s < spec.Submeshes.Length; s++)
            {
                mesh.SetTriangles(spec.Submeshes[s], s);
            }

            if (spec.Bones != null && spec.Bones.Length > 0)
            {
                mesh.boneWeights = spec.Weights;
                Matrix4x4[] bindPoses = new Matrix4x4[spec.Bones.Length];
                for (int i = 0; i < spec.Bones.Length; i++)
                {
                    bindPoses[i] = spec.Bones[i].InvBindPose;
                }
                mesh.bindposes = bindPoses;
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

        private static string ReadString(BinaryReader r)
        {
            int len = r.ReadUInt16();
            byte[] bytes = r.ReadBytes(len);
            return Encoding.UTF8.GetString(bytes);
        }

        private static MeshSpec ReadMeshSpec(BinaryReader r)
        {
            MeshSpec spec = new MeshSpec();
            spec.Name = ReadString(r);
            int submeshCount = r.ReadUInt16();
            spec.SubmeshNames = new string[submeshCount];
            for (int i = 0; i < submeshCount; i++)
            {
                spec.SubmeshNames[i] = ReadString(r);
            }

            int vertCount = (int)r.ReadUInt32();
            spec.Positions = new Vector3[vertCount];
            spec.Normals = new Vector3[vertCount];
            spec.UVs = new Vector2[vertCount];
            spec.Weights = new BoneWeight[vertCount];

            for (int i = 0; i < vertCount; i++)
            {
                spec.Positions[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                spec.Normals[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                spec.UVs[i] = new Vector2(r.ReadSingle(), r.ReadSingle());

                int bwCount = r.ReadByte();
                BoneWeight bw = new BoneWeight();
                for (int k = 0; k < bwCount; k++)
                {
                    int bi = r.ReadUInt16();
                    float w = r.ReadSingle();
                    if (k == 0) { bw.boneIndex0 = bi; bw.weight0 = w; }
                    else if (k == 1) { bw.boneIndex1 = bi; bw.weight1 = w; }
                    else if (k == 2) { bw.boneIndex2 = bi; bw.weight2 = w; }
                    else if (k == 3) { bw.boneIndex3 = bi; bw.weight3 = w; }
                }
                spec.Weights[i] = bw;
            }

            spec.Submeshes = new int[submeshCount][];
            for (int s = 0; s < submeshCount; s++)
            {
                int indexCount = (int)r.ReadUInt32();
                int[] tris = new int[indexCount];
                for (int i = 0; i < indexCount; i++)
                {
                    tris[i] = (int)r.ReadUInt32();
                }
                spec.Submeshes[s] = tris;
            }

            int boneCount = r.ReadUInt16();
            spec.Bones = new BoneSpec[boneCount];
            for (int b = 0; b < boneCount; b++)
            {
                BoneSpec bs = new BoneSpec();
                bs.Name = ReadString(r);
                bs.Parent = r.ReadInt16();
                bs.LocalPos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                bs.LocalRot = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

                Matrix4x4 mat = new Matrix4x4();
                mat.m00 = r.ReadSingle(); mat.m10 = r.ReadSingle(); mat.m20 = r.ReadSingle(); mat.m30 = r.ReadSingle();
                mat.m01 = r.ReadSingle(); mat.m11 = r.ReadSingle(); mat.m21 = r.ReadSingle(); mat.m31 = r.ReadSingle();
                mat.m02 = r.ReadSingle(); mat.m12 = r.ReadSingle(); mat.m22 = r.ReadSingle(); mat.m32 = r.ReadSingle();
                mat.m03 = r.ReadSingle(); mat.m13 = r.ReadSingle(); mat.m23 = r.ReadSingle(); mat.m33 = r.ReadSingle();
                bs.InvBindPose = mat;
                spec.Bones[b] = bs;
            }

            return spec;
        }

        private static AnimSpec ReadAnimSpec(BinaryReader r)
        {
            AnimSpec anim = new AnimSpec();
            anim.Name = ReadString(r);
            anim.Duration = r.ReadSingle();
            anim.Loop = r.ReadByte() != 0;
            int keyCount = r.ReadUInt16();

            anim.Times = new float[keyCount];
            for (int i = 0; i < keyCount; i++)
            {
                anim.Times[i] = r.ReadSingle();
            }

            int rotTrackCount = r.ReadUInt16();
            anim.RotTracks = new Dictionary<string, Quaternion[]>(rotTrackCount);
            for (int i = 0; i < rotTrackCount; i++)
            {
                string path = ReadString(r);
                Quaternion[] qs = new Quaternion[keyCount];
                for (int k = 0; k < keyCount; k++)
                {
                    qs[k] = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                }
                anim.RotTracks[path] = qs;
            }

            int posTrackCount = r.ReadUInt16();
            anim.PosTracks = new Dictionary<string, Vector3[]>(posTrackCount);
            for (int i = 0; i < posTrackCount; i++)
            {
                string path = ReadString(r);
                Vector3[] ps = new Vector3[keyCount];
                for (int k = 0; k < keyCount; k++)
                {
                    ps[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                }
                anim.PosTracks[path] = ps;
            }

            return anim;
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art");
            EnsureFolder("Assets/Art/Characters");
            EnsureFolder("Assets/Art/Characters/Chapter1NPCs");
            EnsureFolder(MaterialsFolder);
            EnsureFolder(MeshesFolder);
            EnsureFolder(AnimationsFolder);
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(PrefabsFolder);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string name = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
