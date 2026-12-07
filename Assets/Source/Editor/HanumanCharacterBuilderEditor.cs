using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Source.Player;

namespace Source.Editor
{
    public static class HanumanCharacterBuilderEditor
    {
        private const string DataPath = "Assets/Art/Characters/Hanuman/Data/Hanuman3DData.bytes";
        private const string TexturesFolder = "Assets/Art/Characters/Hanuman/Textures";
        private const string MaterialsFolder = "Assets/Art/Characters/Hanuman/Materials";
        private const string MeshesFolder = "Assets/Art/Characters/Hanuman/Meshes";
        private const string AnimationsFolder = "Assets/Art/Characters/Hanuman/Animations";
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

        [MenuItem("Project Ayodhya/Build Hanuman 3D Character & Gada")]
        public static void BuildHanumanAssetsAndPrefabs()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[Project Ayodhya] Missing 3D data file at " + DataPath);
                return;
            }

            EnsureFolders();

            MeshSpec hanumanSpec;
            MeshSpec gadaSpec;
            List<AnimSpec> animations;

            using (FileStream fs = File.OpenRead(DataPath))
            using (BinaryReader reader = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(reader.ReadBytes(8));
                if (magic != "HANU3D01")
                {
                    Debug.LogError("[Project Ayodhya] Invalid Hanuman3DData magic header: " + magic);
                    return;
                }

                uint meshCount = reader.ReadUInt32();
                uint animCount = reader.ReadUInt32();
                if (meshCount < 2)
                {
                    Debug.LogError("[Project Ayodhya] Expected at least 2 meshes in Hanuman3DData.");
                    return;
                }

                hanumanSpec = ReadMeshSpec(reader);
                gadaSpec = ReadMeshSpec(reader);
                for (uint m = 2; m < meshCount; m++)
                {
                    ReadMeshSpec(reader);
                }

                animations = new List<AnimSpec>((int)animCount);
                for (uint i = 0; i < animCount; i++)
                {
                    animations.Add(ReadAnimSpec(reader));
                }
            }

            Material[] hanumanMaterials = BuildHanumanMaterials();
            Material gadaMaterial = CreateUrpLitMaterial("Hanuman_Gada", TexturesFolder + "/Hanuman_Gada.png", 0.88f, 0.78f);

            Mesh hanumanMesh = SaveMeshAsset(hanumanSpec, MeshesFolder + "/Hanuman_Mesh.asset");
            Mesh gadaMesh = SaveMeshAsset(gadaSpec, MeshesFolder + "/HanumanGada_Mesh.asset");

            GameObject gadaPrefab = BuildGadaPrefab(gadaMesh, gadaMaterial);
            Dictionary<string, AnimationClip> clipMap = BuildAnimationClips(animations);
            AnimatorController controller = BuildAnimatorController(clipMap);

            BuildHanumanCharacterPrefab(hanumanSpec, hanumanMesh, hanumanMaterials, gadaPrefab, controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Project Ayodhya] Successfully built Lord Hanuman ji Character & Golden Gada prefabs in " + PrefabsFolder);
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "Art");
            EnsureFolder("Assets/Art", "Characters");
            EnsureFolder("Assets/Art/Characters", "Hanuman");
            EnsureFolder("Assets/Art/Characters/Hanuman", "Materials");
            EnsureFolder("Assets/Art/Characters/Hanuman", "Meshes");
            EnsureFolder("Assets/Art/Characters/Hanuman", "Animations");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Characters");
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
            spec.Weights = new BoneWeight[vertCount];

            for (int i = 0; i < vertCount; i++)
            {
                spec.Positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                spec.Normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                spec.UVs[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());

                int wCount = reader.ReadByte();
                BoneWeight bw = new BoneWeight();
                for (int k = 0; k < wCount; k++)
                {
                    int bi = reader.ReadUInt16();
                    float w = reader.ReadSingle();
                    switch (k)
                    {
                        case 0: bw.boneIndex0 = bi; bw.weight0 = w; break;
                        case 1: bw.boneIndex1 = bi; bw.weight1 = w; break;
                        case 2: bw.boneIndex2 = bi; bw.weight2 = w; break;
                        case 3: bw.boneIndex3 = bi; bw.weight3 = w; break;
                    }
                }
                spec.Weights[i] = bw;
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
            spec.Bones = new BoneSpec[boneCount];
            for (int b = 0; b < boneCount; b++)
            {
                BoneSpec bs = new BoneSpec();
                bs.Name = ReadString(reader);
                bs.Parent = reader.ReadInt16();
                bs.LocalPos = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                bs.LocalRot = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

                Matrix4x4 m = new Matrix4x4();
                m.m00 = reader.ReadSingle(); m.m10 = reader.ReadSingle(); m.m20 = reader.ReadSingle(); m.m30 = reader.ReadSingle();
                m.m01 = reader.ReadSingle(); m.m11 = reader.ReadSingle(); m.m21 = reader.ReadSingle(); m.m31 = reader.ReadSingle();
                m.m02 = reader.ReadSingle(); m.m12 = reader.ReadSingle(); m.m22 = reader.ReadSingle(); m.m32 = reader.ReadSingle();
                m.m03 = reader.ReadSingle(); m.m13 = reader.ReadSingle(); m.m23 = reader.ReadSingle(); m.m33 = reader.ReadSingle();
                bs.InvBindPose = m;

                spec.Bones[b] = bs;
            }

            return spec;
        }

        private static AnimSpec ReadAnimSpec(BinaryReader reader)
        {
            AnimSpec anim = new AnimSpec();
            anim.Name = ReadString(reader);
            anim.Duration = reader.ReadSingle();
            anim.Loop = reader.ReadByte() != 0;

            int keyCount = reader.ReadUInt16();
            anim.Times = new float[keyCount];
            for (int i = 0; i < keyCount; i++)
            {
                anim.Times[i] = reader.ReadSingle();
            }

            int rotTrackCount = reader.ReadUInt16();
            anim.RotTracks = new Dictionary<string, Quaternion[]>(rotTrackCount);
            for (int i = 0; i < rotTrackCount; i++)
            {
                string path = ReadString(reader);
                Quaternion[] quats = new Quaternion[keyCount];
                for (int k = 0; k < keyCount; k++)
                {
                    quats[k] = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                }
                anim.RotTracks[path] = quats;
            }

            int posTrackCount = reader.ReadUInt16();
            anim.PosTracks = new Dictionary<string, Vector3[]>(posTrackCount);
            for (int i = 0; i < posTrackCount; i++)
            {
                string path = ReadString(reader);
                Vector3[] poss = new Vector3[keyCount];
                for (int k = 0; k < keyCount; k++)
                {
                    poss[k] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                }
                anim.PosTracks[path] = poss;
            }

            return anim;
        }

        private static Material[] BuildHanumanMaterials()
        {
            return new[]
            {
                CreateUrpLitMaterial("Hanuman_FurSkin", TexturesFolder + "/Hanuman_FurSkin.png", 0.0f, 0.36f),
                CreateUrpLitMaterial("Hanuman_HairBeard", TexturesFolder + "/Hanuman_HairBeard.png", 0.0f, 0.28f),
                CreateUrpLitMaterial("Hanuman_Dhoti", TexturesFolder + "/Hanuman_Dhoti.png", 0.05f, 0.50f),
                CreateUrpLitMaterial("Hanuman_Gold", TexturesFolder + "/Hanuman_Gold.png", 0.85f, 0.76f),
                CreateUrpLitMaterial("Hanuman_Garland", TexturesFolder + "/Hanuman_Garland.png", 0.0f, 0.42f),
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

        private static GameObject BuildGadaPrefab(Mesh gadaMesh, Material gadaMaterial)
        {
            GameObject root = new GameObject("Hanuman_Gada");
            MeshFilter mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = gadaMesh;
            MeshRenderer mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = gadaMaterial;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.28f, 0f);
            col.radius = 0.12f;
            col.height = 0.92f;
            col.isTrigger = true;

            string prefabPath = PrefabsFolder + "/Hanuman_Gada.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static Dictionary<string, AnimationClip> BuildAnimationClips(List<AnimSpec> animations)
        {
            Dictionary<string, AnimationClip> result = new Dictionary<string, AnimationClip>();
            foreach (AnimSpec anim in animations)
            {
                string clipPath = AnimationsFolder + "/" + anim.Name + ".anim";
                AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                AnimationClip clip = existing != null ? existing : new AnimationClip();
                clip.ClearCurves();
                clip.name = anim.Name;
                clip.frameRate = 30f;

                foreach (KeyValuePair<string, Quaternion[]> kvp in anim.RotTracks)
                {
                    AnimationCurve cx = new AnimationCurve();
                    AnimationCurve cy = new AnimationCurve();
                    AnimationCurve cz = new AnimationCurve();
                    AnimationCurve cw = new AnimationCurve();

                    for (int i = 0; i < anim.Times.Length; i++)
                    {
                        float t = anim.Times[i];
                        Quaternion q = kvp.Value[i];
                        cx.AddKey(t, q.x);
                        cy.AddKey(t, q.y);
                        cz.AddKey(t, q.z);
                        cw.AddKey(t, q.w);
                    }

                    clip.SetCurve(kvp.Key, typeof(Transform), "localRotation.x", cx);
                    clip.SetCurve(kvp.Key, typeof(Transform), "localRotation.y", cy);
                    clip.SetCurve(kvp.Key, typeof(Transform), "localRotation.z", cz);
                    clip.SetCurve(kvp.Key, typeof(Transform), "localRotation.w", cw);
                }

                foreach (KeyValuePair<string, Vector3[]> kvp in anim.PosTracks)
                {
                    AnimationCurve px = new AnimationCurve();
                    AnimationCurve py = new AnimationCurve();
                    AnimationCurve pz = new AnimationCurve();

                    for (int i = 0; i < anim.Times.Length; i++)
                    {
                        float t = anim.Times[i];
                        Vector3 v = kvp.Value[i];
                        px.AddKey(t, v.x);
                        py.AddKey(t, v.y);
                        pz.AddKey(t, v.z);
                    }

                    clip.SetCurve(kvp.Key, typeof(Transform), "localPosition.x", px);
                    clip.SetCurve(kvp.Key, typeof(Transform), "localPosition.y", py);
                    clip.SetCurve(kvp.Key, typeof(Transform), "localPosition.z", pz);
                }

                clip.EnsureQuaternionContinuity();

                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = anim.Loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                if (existing == null)
                {
                    AssetDatabase.CreateAsset(clip, clipPath);
                }
                else
                {
                    EditorUtility.SetDirty(clip);
                }

                result[anim.Name] = clip;
            }

            return result;
        }

        private static AnimatorController BuildAnimatorController(Dictionary<string, AnimationClip> clips)
        {
            string controllerPath = AnimationsFolder + "/Hanuman_AnimatorController.controller";
            if (File.Exists(controllerPath))
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);

            AnimatorControllerParameter[] existingParams = controller.parameters;
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            existingParams = controller.parameters;
            for (int i = 0; i < existingParams.Length; i++)
            {
                if (existingParams[i].name == "IsGrounded")
                {
                    existingParams[i].defaultBool = true;
                }
            }
            controller.parameters = existingParams;

            controller.AddParameter("PoseState", AnimatorControllerParameterType.Int);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Defeat", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;

            AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree locomotionTree, 0);
            locomotionTree.blendType = BlendTreeType.Simple1D;
            locomotionTree.blendParameter = "MoveSpeed";
            locomotionTree.useAutomaticThresholds = false;
            locomotionTree.AddChild(clips["Hanuman_Idle"], 0f);
            locomotionTree.AddChild(clips["Hanuman_Walk"], 0.5f);
            locomotionTree.AddChild(clips["Hanuman_Run"], 1.0f);
            rootSm.defaultState = locomotionState;

            AnimatorState namasteState = rootSm.AddState("Namaste");
            namasteState.motion = clips["Hanuman_Namaste"];

            AnimatorState victoryState = rootSm.AddState("Victory");
            victoryState.motion = clips["Hanuman_Victory"];

            AnimatorState jumpState = rootSm.AddState("Jump");
            jumpState.motion = clips["Hanuman_Jump"];

            AnimatorState attackState = rootSm.AddState("Attack");
            attackState.motion = clips["Hanuman_Attack"];

            AnimatorState hitState = rootSm.AddState("Hit");
            hitState.motion = clips["Hanuman_Hit"];

            AnimatorState defeatState = rootSm.AddState("Defeat");
            defeatState.motion = clips["Hanuman_Defeat"];

            // Locomotion <-> Namaste (PoseState == 1)
            AnimatorStateTransition toNamaste = locomotionState.AddTransition(namasteState);
            toNamaste.AddCondition(AnimatorConditionMode.Equals, 1, "PoseState");
            toNamaste.hasExitTime = false;
            toNamaste.duration = 0.2f;

            AnimatorStateTransition namasteToLoco = namasteState.AddTransition(locomotionState);
            namasteToLoco.AddCondition(AnimatorConditionMode.Equals, 0, "PoseState");
            namasteToLoco.hasExitTime = false;
            namasteToLoco.duration = 0.2f;

            // Locomotion <-> Victory (PoseState == 2)
            AnimatorStateTransition toVictory = locomotionState.AddTransition(victoryState);
            toVictory.AddCondition(AnimatorConditionMode.Equals, 2, "PoseState");
            toVictory.hasExitTime = false;
            toVictory.duration = 0.2f;

            AnimatorStateTransition victoryToLoco = victoryState.AddTransition(locomotionState);
            victoryToLoco.AddCondition(AnimatorConditionMode.Equals, 0, "PoseState");
            victoryToLoco.hasExitTime = false;
            victoryToLoco.duration = 0.2f;

            // Namaste <-> Victory
            AnimatorStateTransition namasteToVictory = namasteState.AddTransition(victoryState);
            namasteToVictory.AddCondition(AnimatorConditionMode.Equals, 2, "PoseState");
            namasteToVictory.hasExitTime = false;
            namasteToVictory.duration = 0.2f;

            AnimatorStateTransition victoryToNamaste = victoryState.AddTransition(namasteState);
            victoryToNamaste.AddCondition(AnimatorConditionMode.Equals, 1, "PoseState");
            victoryToNamaste.hasExitTime = false;
            victoryToNamaste.duration = 0.2f;

            // Jump
            AnimatorStateTransition anyJump = rootSm.AddAnyStateTransition(jumpState);
            anyJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            anyJump.hasExitTime = false;
            anyJump.duration = 0.08f;
            anyJump.canTransitionToSelf = false;

            AnimatorStateTransition jumpToLoco = jumpState.AddTransition(locomotionState);
            jumpToLoco.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToLoco.hasExitTime = true;
            jumpToLoco.exitTime = 0.80f;
            jumpToLoco.duration = 0.14f;

            // Attack (Gada Smash)
            AnimatorStateTransition anyAttack = rootSm.AddAnyStateTransition(attackState);
            anyAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyAttack.hasExitTime = false;
            anyAttack.duration = 0.08f;
            anyAttack.canTransitionToSelf = false;

            AnimatorStateTransition attackToLoco = attackState.AddTransition(locomotionState);
            attackToLoco.hasExitTime = true;
            attackToLoco.exitTime = 0.88f;
            attackToLoco.duration = 0.12f;

            // Hit
            AnimatorStateTransition anyHit = rootSm.AddAnyStateTransition(hitState);
            anyHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            anyHit.hasExitTime = false;
            anyHit.duration = 0.06f;

            AnimatorStateTransition hitToLoco = hitState.AddTransition(locomotionState);
            hitToLoco.hasExitTime = true;
            hitToLoco.exitTime = 0.85f;
            hitToLoco.duration = 0.12f;

            // Defeat
            AnimatorStateTransition anyDefeat = rootSm.AddAnyStateTransition(defeatState);
            anyDefeat.AddCondition(AnimatorConditionMode.If, 0f, "Defeat");
            anyDefeat.hasExitTime = false;
            anyDefeat.duration = 0.10f;
            anyDefeat.canTransitionToSelf = false;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Avatar BuildAndSaveAvatars(GameObject hanumanRoot)
        {
            Avatar genericAvatar = AvatarBuilder.BuildGenericAvatar(hanumanRoot, "");
            genericAvatar.name = "Hanuman_GenericAvatar";
            SaveOrReplaceAsset(genericAvatar, AnimationsFolder + "/Hanuman_GenericAvatar.asset");

            HumanDescription desc = CreateHumanDescription(hanumanRoot);
            Avatar humanoidAvatar = AvatarBuilder.BuildHumanAvatar(hanumanRoot, desc);
            humanoidAvatar.name = "Hanuman_HumanoidAvatar";
            SaveOrReplaceAsset(humanoidAvatar, AnimationsFolder + "/Hanuman_HumanoidAvatar.asset");

            return genericAvatar;
        }

        private static void SaveOrReplaceAsset(Object asset, string path)
        {
            Object existing = AssetDatabase.LoadAssetAtPath<Object>(path);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(asset, path);
        }

        private static HumanDescription CreateHumanDescription(GameObject root)
        {
            Dictionary<string, string> humanMapping = new Dictionary<string, string>
            {
                { "Hips", "Hips" },
                { "Spine", "Spine" },
                { "Chest", "Chest" },
                { "UpperChest", "UpperChest" },
                { "Neck", "Neck" },
                { "Head", "Head" },
                { "LeftShoulder", "LeftShoulder" },
                { "LeftUpperArm", "LeftUpperArm" },
                { "LeftLowerArm", "LeftLowerArm" },
                { "LeftHand", "LeftHand" },
                { "RightShoulder", "RightShoulder" },
                { "RightUpperArm", "RightUpperArm" },
                { "RightLowerArm", "RightLowerArm" },
                { "RightHand", "RightHand" },
                { "LeftUpperLeg", "LeftUpperLeg" },
                { "LeftLowerLeg", "LeftLowerLeg" },
                { "LeftFoot", "LeftFoot" },
                { "LeftToes", "LeftToes" },
                { "RightUpperLeg", "RightUpperLeg" },
                { "RightLowerLeg", "RightLowerLeg" },
                { "RightFoot", "RightFoot" },
                { "RightToes", "RightToes" },
            };

            List<HumanBone> humanBones = new List<HumanBone>();
            foreach (KeyValuePair<string, string> kvp in humanMapping)
            {
                humanBones.Add(new HumanBone
                {
                    boneName = kvp.Key,
                    humanName = kvp.Value,
                    limit = new HumanLimit { useDefaultValues = true }
                });
            }

            List<SkeletonBone> skeletonBones = new List<SkeletonBone>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                skeletonBones.Add(new SkeletonBone
                {
                    name = t.name,
                    position = t.localPosition,
                    rotation = t.localRotation,
                    scale = t.localScale
                });
            }

            return new HumanDescription
            {
                human = humanBones.ToArray(),
                skeleton = skeletonBones.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };
        }

        private static void BuildHanumanCharacterPrefab(
            MeshSpec hanumanSpec,
            Mesh hanumanMesh,
            Material[] hanumanMaterials,
            GameObject gadaPrefab,
            AnimatorController controller)
        {
            GameObject hanuman = new GameObject("Hanuman_Character");

            CharacterController cc = hanuman.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1.02f, 0f);
            cc.height = 2.04f;
            cc.radius = 0.36f;

            Transform[] boneTransforms = InstantiateBoneHierarchy(hanuman.transform, hanumanSpec.Bones);
            Dictionary<string, Transform> boneByName = new Dictionary<string, Transform>(boneTransforms.Length);
            foreach (Transform bt in boneTransforms)
            {
                boneByName[bt.name] = bt;
            }

            GameObject meshObj = new GameObject("Hanuman_Mesh");
            meshObj.transform.SetParent(hanuman.transform, false);
            SkinnedMeshRenderer smr = meshObj.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = hanumanMesh;
            smr.sharedMaterials = hanumanMaterials;
            smr.bones = boneTransforms;
            smr.rootBone = boneByName["Hips"];
            smr.updateWhenOffscreen = true;

            // RightHandSocket Gada (active during Idle, Walk, Run, Attack, Victory)
            GameObject handGada = (GameObject)PrefabUtility.InstantiatePrefab(gadaPrefab);
            handGada.name = "Hanuman_Gada_Hand";
            handGada.transform.SetParent(boneByName["RightHandSocket"], false);
            handGada.transform.localPosition = Vector3.zero;
            handGada.transform.localRotation = Quaternion.Euler(86f, 0f, -14f);
            handGada.SetActive(true);

            // ShoulderGadaSocket Gada (cradled against left shoulder during Namaste matching portrait)
            GameObject shoulderGada = (GameObject)PrefabUtility.InstantiatePrefab(gadaPrefab);
            shoulderGada.name = "Hanuman_Gada_Shoulder";
            shoulderGada.transform.SetParent(boneByName["ShoulderGadaSocket"], false);
            shoulderGada.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            shoulderGada.transform.localRotation = Quaternion.identity;
            shoulderGada.SetActive(false);

            Avatar genericAvatar = BuildAndSaveAvatars(hanuman);
            Animator animator = hanuman.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = genericAvatar;
            animator.applyRootMotion = false;

            HanumanAnimationDriver driver = hanuman.AddComponent<HanumanAnimationDriver>();
            SerializedObject driverSo = new SerializedObject(driver);
            driverSo.FindProperty("_animatorComponent").objectReferenceValue = animator;
            driverSo.FindProperty("_handGadaVisual").objectReferenceValue = handGada;
            driverSo.FindProperty("_shoulderGadaVisual").objectReferenceValue = shoulderGada;
            driverSo.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = PrefabsFolder + "/Hanuman_Character.prefab";
            PrefabUtility.SaveAsPrefabAsset(hanuman, prefabPath);
            Object.DestroyImmediate(hanuman);
        }
    }
}
