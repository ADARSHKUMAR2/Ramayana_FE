using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Source.Player;

namespace Source.Editor
{
    public static class SitaCharacterBuilderEditor
    {
        private const string DataPath = "Assets/Art/Characters/Sita/Data/Sita3DData.bytes";
        private const string TexturesFolder = "Assets/Art/Characters/Sita/Textures";
        private const string MaterialsFolder = "Assets/Art/Characters/Sita/Materials";
        private const string MeshesFolder = "Assets/Art/Characters/Sita/Meshes";
        private const string AnimationsFolder = "Assets/Art/Characters/Sita/Animations";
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

        [MenuItem("Project Ayodhya/Build Sita 3D Character & Lotus")]
        public static void BuildSitaAssetsAndPrefabs()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[Project Ayodhya] Missing 3D data file at " + DataPath);
                return;
            }

            EnsureFolders();

            MeshSpec sitaSpec;
            MeshSpec lotusSpec;
            List<AnimSpec> animations;

            using (FileStream fs = File.OpenRead(DataPath))
            using (BinaryReader reader = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(reader.ReadBytes(8));
                if (magic != "SITA3D01")
                {
                    Debug.LogError("[Project Ayodhya] Invalid Sita3DData magic header: " + magic);
                    return;
                }

                sitaSpec = ReadMeshSpec(reader);
                lotusSpec = ReadMeshSpec(reader);

                int animCount = reader.ReadUInt16();
                animations = new List<AnimSpec>(animCount);
                for (int i = 0; i < animCount; i++)
                {
                    animations.Add(ReadAnimSpec(reader));
                }
            }

            Material[] sitaMaterials = BuildSitaMaterials();
            Material lotusMaterial = CreateUrpLitMaterial("Sita_Lotus", TexturesFolder + "/Sita_Lotus.png", 0.0f, 0.48f);

            Mesh sitaMesh = SaveMeshAsset(sitaSpec, MeshesFolder + "/Sita_Mesh.asset");
            Mesh lotusMesh = SaveMeshAsset(lotusSpec, MeshesFolder + "/SitaLotus_Mesh.asset");

            GameObject lotusPrefab = BuildLotusPrefab(lotusMesh, lotusMaterial);
            Dictionary<string, AnimationClip> clipMap = BuildAnimationClips(animations);
            AnimatorController controller = BuildAnimatorController(clipMap);

            BuildSitaCharacterPrefab(sitaSpec, sitaMesh, sitaMaterials, lotusPrefab, controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Project Ayodhya] Built Goddess Sita 3D character, Lotus prop, Avatars, and 8 Animations successfully.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art/Characters/Sita", "Materials");
            EnsureFolder("Assets/Art/Characters/Sita", "Meshes");
            EnsureFolder("Assets/Art/Characters/Sita", "Animations");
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

            int frameCount = reader.ReadUInt16();
            anim.Times = new float[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                anim.Times[i] = reader.ReadSingle();
            }

            int rotCount = reader.ReadUInt16();
            anim.RotTracks = new Dictionary<string, Quaternion[]>(rotCount);
            for (int r = 0; r < rotCount; r++)
            {
                string path = ReadString(reader);
                Quaternion[] quats = new Quaternion[frameCount];
                for (int f = 0; f < frameCount; f++)
                {
                    quats[f] = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                }
                anim.RotTracks[path] = quats;
            }

            int posCount = reader.ReadUInt16();
            anim.PosTracks = new Dictionary<string, Vector3[]>(posCount);
            for (int p = 0; p < posCount; p++)
            {
                string path = ReadString(reader);
                Vector3[] poss = new Vector3[frameCount];
                for (int f = 0; f < frameCount; f++)
                {
                    poss[f] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                }
                anim.PosTracks[path] = poss;
            }

            return anim;
        }

        private static Material[] BuildSitaMaterials()
        {
            return new[]
            {
                CreateUrpLitMaterial("Sita_Skin", TexturesFolder + "/Sita_Skin.png", 0.0f, 0.36f),
                CreateUrpLitMaterial("Sita_Hair", TexturesFolder + "/Sita_Hair.png", 0.0f, 0.28f),
                CreateUrpLitMaterial("Sita_Saree", TexturesFolder + "/Sita_Saree.png", 0.08f, 0.48f),
                CreateUrpLitMaterial("Sita_Blouse", TexturesFolder + "/Sita_Blouse.png", 0.05f, 0.38f),
                CreateUrpLitMaterial("Sita_Ornaments", TexturesFolder + "/Sita_Ornaments.png", 0.80f, 0.70f),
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

        private static GameObject BuildLotusPrefab(Mesh lotusMesh, Material lotusMaterial)
        {
            GameObject root = new GameObject("Sita_Lotus");
            root.AddComponent<MeshFilter>().sharedMesh = lotusMesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = lotusMaterial;

            string prefabPath = PrefabsFolder + "/Sita_Lotus.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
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
            string controllerPath = AnimationsFolder + "/Sita_AnimatorController.controller";
            if (File.Exists(controllerPath))
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("PoseState", AnimatorControllerParameterType.Int);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Defeat", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;

            AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree locomotionTree, 0);
            locomotionTree.blendType = BlendTreeType.Simple1D;
            locomotionTree.blendParameter = "MoveSpeed";
            locomotionTree.useAutomaticThresholds = false;
            locomotionTree.AddChild(clips["Sita_Idle"], 0f);
            locomotionTree.AddChild(clips["Sita_Walk"], 0.5f);
            locomotionTree.AddChild(clips["Sita_Run"], 1.0f);
            rootSm.defaultState = locomotionState;

            AnimatorState namasteState = rootSm.AddState("Namaste");
            namasteState.motion = clips["Sita_Namaste"];

            AnimatorState lotusState = rootSm.AddState("HoldLotus");
            lotusState.motion = clips["Sita_HoldLotus"];

            AnimatorState jumpState = rootSm.AddState("Jump");
            jumpState.motion = clips["Sita_Jump"];

            AnimatorState hitState = rootSm.AddState("Hit");
            hitState.motion = clips["Sita_Hit"];

            AnimatorState defeatState = rootSm.AddState("Defeat");
            defeatState.motion = clips["Sita_Defeat"];

            // Locomotion <-> Namaste (PoseState == 1)
            AnimatorStateTransition toNamaste = locomotionState.AddTransition(namasteState);
            toNamaste.AddCondition(AnimatorConditionMode.Equals, 1, "PoseState");
            toNamaste.hasExitTime = false;
            toNamaste.duration = 0.2f;

            AnimatorStateTransition namasteToLoco = namasteState.AddTransition(locomotionState);
            namasteToLoco.AddCondition(AnimatorConditionMode.Equals, 0, "PoseState");
            namasteToLoco.hasExitTime = false;
            namasteToLoco.duration = 0.2f;

            // Locomotion <-> HoldLotus (PoseState == 2)
            AnimatorStateTransition toLotus = locomotionState.AddTransition(lotusState);
            toLotus.AddCondition(AnimatorConditionMode.Equals, 2, "PoseState");
            toLotus.hasExitTime = false;
            toLotus.duration = 0.2f;

            AnimatorStateTransition lotusToLoco = lotusState.AddTransition(locomotionState);
            lotusToLoco.AddCondition(AnimatorConditionMode.Equals, 0, "PoseState");
            lotusToLoco.hasExitTime = false;
            lotusToLoco.duration = 0.2f;

            // Namaste <-> HoldLotus
            AnimatorStateTransition namasteToLotus = namasteState.AddTransition(lotusState);
            namasteToLotus.AddCondition(AnimatorConditionMode.Equals, 2, "PoseState");
            namasteToLotus.hasExitTime = false;
            namasteToLotus.duration = 0.2f;

            AnimatorStateTransition lotusToNamaste = lotusState.AddTransition(namasteState);
            lotusToNamaste.AddCondition(AnimatorConditionMode.Equals, 1, "PoseState");
            lotusToNamaste.hasExitTime = false;
            lotusToNamaste.duration = 0.2f;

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

        private static Avatar BuildAndSaveAvatars(GameObject sitaRoot)
        {
            Avatar genericAvatar = AvatarBuilder.BuildGenericAvatar(sitaRoot, "");
            genericAvatar.name = "Sita_GenericAvatar";
            SaveOrReplaceAsset(genericAvatar, AnimationsFolder + "/Sita_GenericAvatar.asset");

            HumanDescription desc = CreateHumanDescription(sitaRoot);
            Avatar humanoidAvatar = AvatarBuilder.BuildHumanAvatar(sitaRoot, desc);
            humanoidAvatar.name = "Sita_HumanoidAvatar";
            SaveOrReplaceAsset(humanoidAvatar, AnimationsFolder + "/Sita_HumanoidAvatar.asset");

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

        private static void BuildSitaCharacterPrefab(
            MeshSpec sitaSpec,
            Mesh sitaMesh,
            Material[] sitaMaterials,
            GameObject lotusPrefab,
            AnimatorController controller)
        {
            GameObject sita = new GameObject("Sita_Character");

            CharacterController cc = sita.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.86f, 0f);
            cc.height = 1.72f;
            cc.radius = 0.30f;

            Transform[] boneTransforms = InstantiateBoneHierarchy(sita.transform, sitaSpec.Bones);
            Dictionary<string, Transform> boneByName = new Dictionary<string, Transform>(boneTransforms.Length);
            foreach (Transform bt in boneTransforms)
            {
                boneByName[bt.name] = bt;
            }

            GameObject meshObj = new GameObject("Sita_Mesh");
            meshObj.transform.SetParent(sita.transform, false);
            SkinnedMeshRenderer smr = meshObj.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = sitaMesh;
            smr.sharedMaterials = sitaMaterials;
            smr.bones = boneTransforms;
            smr.rootBone = boneByName["Hips"];
            smr.updateWhenOffscreen = true;

            // Attach separate Pink Lotus prop into RightHandSocket (toggled automatically when PoseState == HoldLotus)
            GameObject lotusInstance = (GameObject)PrefabUtility.InstantiatePrefab(lotusPrefab);
            lotusInstance.name = "Sita_Lotus";
            lotusInstance.transform.SetParent(boneByName["RightHandSocket"], false);
            lotusInstance.transform.localPosition = new Vector3(0f, 0.04f, 0.02f);
            lotusInstance.transform.localRotation = Quaternion.Euler(10f, 0f, -28f);
            lotusInstance.SetActive(false);

            Avatar genericAvatar = BuildAndSaveAvatars(sita);
            Animator animator = sita.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = genericAvatar;
            animator.applyRootMotion = false;

            SitaAnimationDriver driver = sita.AddComponent<SitaAnimationDriver>();
            SerializedObject driverSo = new SerializedObject(driver);
            driverSo.FindProperty("_animatorComponent").objectReferenceValue = animator;
            driverSo.FindProperty("_lotusVisual").objectReferenceValue = lotusInstance;
            driverSo.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = PrefabsFolder + "/Sita_Character.prefab";
            PrefabUtility.SaveAsPrefabAsset(sita, prefabPath);
            Object.DestroyImmediate(sita);
        }
    }
}
