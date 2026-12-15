using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Source.Combat;
using Source.Enemies;

namespace Source.Editor
{
    public static class RakshasaCharacterBuilderEditor
    {
        private const string CharacterRoot = "Assets/Art/Characters/Enemies/Rakshasa";
        private const string DataPath = CharacterRoot + "/Data/Rakshasa3DData.bytes";
        private const string TexturesFolder = CharacterRoot + "/Textures";
        private const string MaterialFolder = CharacterRoot + "/Materials";
        private const string MeshesFolder = CharacterRoot + "/Meshes";
        private const string AnimationFolder = CharacterRoot + "/Animations";
        private const string PrefabFolder = "Assets/Prefabs/Enemies";
        private const string PrefabPath = PrefabFolder + "/Rakshasa_Enemy.prefab";
        private const string TrishulPrefabPath = PrefabFolder + "/Rakshasa_Trishul.prefab";
        private const string ControllerPath = AnimationFolder + "/Rakshasa_AnimatorController.controller";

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

        [MenuItem("Project Ayodhya/Build Rakshasa Enemy Character")]
        public static void BuildRakshasaEnemyCharacter()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[Project Ayodhya] Missing Rakshasa 3D data at " + DataPath);
                return;
            }

            EnsureFolders();

            MeshSpec rakshasaSpec;
            MeshSpec trishulSpec;
            List<AnimSpec> animations;

            using (FileStream fs = File.OpenRead(DataPath))
            using (BinaryReader reader = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(reader.ReadBytes(8));
                if (magic != "RAKS3D01")
                {
                    Debug.LogError("[Project Ayodhya] Invalid Rakshasa3DData magic header: " + magic);
                    return;
                }

                rakshasaSpec = ReadMeshSpec(reader);
                trishulSpec = ReadMeshSpec(reader);

                int animCount = reader.ReadUInt16();
                animations = new List<AnimSpec>(animCount);
                for (int i = 0; i < animCount; i++)
                {
                    animations.Add(ReadAnimSpec(reader));
                }
            }

            Material[] rakshasaMaterials = BuildRakshasaMaterials();
            Material weaponMaterial = CreateUrpLitMaterial("Rakshasa_Weapon", TexturesFolder + "/Rakshasa_Weapon.png", 0.72f, 0.42f);

            Mesh rakshasaMesh = SaveMeshAsset(rakshasaSpec, MeshesFolder + "/Rakshasa_Mesh.asset");
            Mesh trishulMesh = SaveMeshAsset(trishulSpec, MeshesFolder + "/RakshasaTrishul_Mesh.asset");

            GameObject trishulPrefab = BuildTrishulPrefab(trishulMesh, weaponMaterial);
            Dictionary<string, AnimationClip> clipMap = BuildAnimationClips(animations);
            AnimatorController controller = BuildAnimatorController(clipMap);

            GameObject enemyPrefab = BuildRakshasaPrefab(rakshasaSpec, rakshasaMesh, rakshasaMaterials, trishulPrefab, controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = enemyPrefab;
            EditorGUIUtility.PingObject(enemyPrefab);
            Debug.Log("[Project Ayodhya] Built rigged Rakshasa Warrior, Trishul weapon, Avatars, and 8 animations at " + PrefabPath);
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art/Characters", "Enemies");
            EnsureFolder("Assets/Art/Characters/Enemies", "Rakshasa");
            EnsureFolder(CharacterRoot, "Materials");
            EnsureFolder(CharacterRoot, "Meshes");
            EnsureFolder(CharacterRoot, "Animations");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Enemies");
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

        private static Material[] BuildRakshasaMaterials()
        {
            return new[]
            {
                CreateUrpLitMaterial("Rakshasa_Skin", TexturesFolder + "/Rakshasa_Skin.png", 0.05f, 0.34f),
                CreateUrpLitMaterial("Rakshasa_Hair", TexturesFolder + "/Rakshasa_Hair.png", 0.0f, 0.24f),
                CreateUrpLitMaterial("Rakshasa_Cloth", TexturesFolder + "/Rakshasa_Cloth.png", 0.05f, 0.36f),
                CreateUrpLitMaterial("Rakshasa_GoldArmor", TexturesFolder + "/Rakshasa_GoldArmor.png", 0.80f, 0.68f),
            };
        }

        private static Material CreateUrpLitMaterial(string matName, string texturePath, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            string assetPath = MaterialFolder + "/" + matName + ".mat";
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

        private static GameObject BuildTrishulPrefab(Mesh trishulMesh, Material weaponMaterial)
        {
            GameObject root = new GameObject("Rakshasa_Trishul");
            root.AddComponent<MeshFilter>().sharedMesh = trishulMesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = weaponMaterial;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, TrishulPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static Dictionary<string, AnimationClip> BuildAnimationClips(List<AnimSpec> animations)
        {
            Dictionary<string, AnimationClip> result = new Dictionary<string, AnimationClip>();
            foreach (AnimSpec anim in animations)
            {
                string clipPath = AnimationFolder + "/" + anim.Name + ".anim";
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

                if (anim.Name == "Rakshasa_Run") ApplyRamaRun(clip);
                result[anim.Name] = clip;
            }

            return result;
        }

        [MenuItem("Project Ayodhya/Sync Rakshasa Run With Rama")]
        public static void SyncRun()
        {
            var run = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimationFolder + "/Rakshasa_Run.anim");
            Undo.RecordObject(run, "Sync Rakshasa run");
            ApplyRamaRun(run);
            AssetDatabase.SaveAssetIfDirty(run);
        }

        private static void ApplyRamaRun(AnimationClip run)
        {
            var source = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/Art/Characters/Rama/Animations/Rama_Run.anim");
            if (!source || !run) throw new InvalidDataException("Missing run clip.");
            // Both generic rigs share body paths. Keep the enemy's sash and skip Rama's accessories.
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                if (binding.type != typeof(Transform) || binding.path.Contains("/Cape") ||
                    binding.path.Contains("/Bow")) continue;
                var curve = AnimationUtility.GetEditorCurve(source, binding);
                if (binding.path == "Hips" && binding.propertyName == "m_LocalPosition.y")
                {
                    // Preserve the bind height difference between the two skeletons.
                    var keys = curve.keys;
                    for (int i = 0; i < keys.Length; i++) keys[i].value += 1.08f - 0.94f;
                    curve.keys = keys;
                }
                AnimationUtility.SetEditorCurve(run, binding, curve);
            }
            run.EnsureQuaternionContinuity();
            EditorUtility.SetDirty(run);
        }

        private static AnimatorController BuildAnimatorController(Dictionary<string, AnimationClip> clips)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsPatrolling", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsDefending", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Victory", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;

            // Locomotion 1D BlendTree (Idle -> Patrol -> Walk -> Run)
            AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree locomotionTree, 0);
            locomotionTree.blendType = BlendTreeType.Simple1D;
            locomotionTree.blendParameter = "MoveSpeed";
            locomotionTree.useAutomaticThresholds = false;
            locomotionTree.AddChild(clips["Rakshasa_Idle"], 0.0f);
            locomotionTree.AddChild(clips["Rakshasa_Patrol"], 0.33f);
            locomotionTree.AddChild(clips["Rakshasa_Walk"], 0.66f);
            locomotionTree.AddChild(clips["Rakshasa_Run"], 1.0f);
            rootSm.defaultState = locomotionState;

            AnimatorState patrolState = rootSm.AddState("Patrol");
            patrolState.motion = clips["Rakshasa_Patrol"];

            AnimatorState defenseState = rootSm.AddState("Defense");
            defenseState.motion = clips["Rakshasa_Defense"];

            AnimatorState attackState = rootSm.AddState("Attack");
            attackState.motion = clips["Rakshasa_Attack"];

            AnimatorState winState = rootSm.AddState("Win");
            winState.motion = clips["Rakshasa_Win"];

            AnimatorState dieState = rootSm.AddState("Die");
            dieState.motion = clips["Rakshasa_Die"];

            // Locomotion <-> Patrol
            AnimatorStateTransition toPatrol = locomotionState.AddTransition(patrolState);
            toPatrol.AddCondition(AnimatorConditionMode.If, 0f, "IsPatrolling");
            toPatrol.hasExitTime = false;
            toPatrol.duration = 0.16f;

            AnimatorStateTransition patrolToLoco = patrolState.AddTransition(locomotionState);
            patrolToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsPatrolling");
            patrolToLoco.hasExitTime = false;
            patrolToLoco.duration = 0.16f;

            // Locomotion / Patrol <-> Defense
            AnimatorStateTransition toDefense = locomotionState.AddTransition(defenseState);
            toDefense.AddCondition(AnimatorConditionMode.If, 0f, "IsDefending");
            toDefense.hasExitTime = false;
            toDefense.duration = 0.12f;

            AnimatorStateTransition patrolToDefense = patrolState.AddTransition(defenseState);
            patrolToDefense.AddCondition(AnimatorConditionMode.If, 0f, "IsDefending");
            patrolToDefense.hasExitTime = false;
            patrolToDefense.duration = 0.12f;

            AnimatorStateTransition defenseToLoco = defenseState.AddTransition(locomotionState);
            defenseToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefending");
            defenseToLoco.hasExitTime = false;
            defenseToLoco.duration = 0.14f;

            // Attack
            AnimatorStateTransition anyAttack = rootSm.AddAnyStateTransition(attackState);
            anyAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyAttack.hasExitTime = false;
            anyAttack.duration = 0.08f;
            anyAttack.canTransitionToSelf = false;

            AnimatorStateTransition attackToLoco = attackState.AddTransition(locomotionState);
            attackToLoco.hasExitTime = true;
            attackToLoco.exitTime = 0.90f;
            attackToLoco.duration = 0.14f;

            // Win / Victory
            AnimatorStateTransition anyWin = rootSm.AddAnyStateTransition(winState);
            anyWin.AddCondition(AnimatorConditionMode.If, 0f, "Victory");
            anyWin.hasExitTime = false;
            anyWin.duration = 0.14f;
            anyWin.canTransitionToSelf = false;

            // Die
            AnimatorStateTransition anyDie = rootSm.AddAnyStateTransition(dieState);
            anyDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            anyDie.hasExitTime = false;
            anyDie.duration = 0.10f;
            anyDie.canTransitionToSelf = false;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Avatar BuildAndSaveAvatars(GameObject rakshasaRoot)
        {
            Avatar genericAvatar = AvatarBuilder.BuildGenericAvatar(rakshasaRoot, "");
            genericAvatar.name = "Rakshasa_GenericAvatar";
            SaveOrReplaceAsset(genericAvatar, AnimationFolder + "/Rakshasa_GenericAvatar.asset");

            HumanDescription desc = CreateHumanDescription(rakshasaRoot);
            Avatar humanoidAvatar = AvatarBuilder.BuildHumanAvatar(rakshasaRoot, desc);
            humanoidAvatar.name = "Rakshasa_HumanoidAvatar";
            SaveOrReplaceAsset(humanoidAvatar, AnimationFolder + "/Rakshasa_HumanoidAvatar.asset");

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

        private static GameObject BuildRakshasaPrefab(
            MeshSpec rakshasaSpec,
            Mesh rakshasaMesh,
            Material[] rakshasaMaterials,
            GameObject trishulPrefab,
            AnimatorController controller)
        {
            GameObject root = new GameObject("Rakshasa_Enemy");

            CharacterController cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1.12f, 0f);
            cc.height = 2.25f;
            cc.radius = 0.45f;

            Transform[] boneTransforms = InstantiateBoneHierarchy(root.transform, rakshasaSpec.Bones);
            Dictionary<string, Transform> boneByName = new Dictionary<string, Transform>(boneTransforms.Length);
            foreach (Transform bt in boneTransforms)
            {
                boneByName[bt.name] = bt;
            }

            GameObject meshObj = new GameObject("Rakshasa_Mesh");
            meshObj.transform.SetParent(root.transform, false);
            SkinnedMeshRenderer smr = meshObj.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = rakshasaMesh;
            smr.sharedMaterials = rakshasaMaterials;
            smr.bones = boneTransforms;
            smr.rootBone = boneByName["Hips"];
            smr.updateWhenOffscreen = true;

            // Attach separate 3D Trishul spear prefab into WeaponHandSocket
            GameObject trishulInstance = (GameObject)PrefabUtility.InstantiatePrefab(trishulPrefab);
            trishulInstance.name = "Rakshasa_Trishul";
            trishulInstance.transform.SetParent(boneByName["WeaponHandSocket"], false);
            trishulInstance.transform.localPosition = Vector3.zero;
            trishulInstance.transform.localRotation = Quaternion.identity;

            Avatar genericAvatar = BuildAndSaveAvatars(root);
            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = genericAvatar;
            animator.applyRootMotion = false;

            Health health = root.AddComponent<Health>();
            SerializedObject healthSo = new SerializedObject(health);
            healthSo.FindProperty("_maximumHealth").floatValue = 150f;
            healthSo.FindProperty("_defeatBehaviour").enumValueIndex = (int)DefeatBehaviour.None;
            healthSo.ApplyModifiedPropertiesWithoutUndo();

            EnemyAnimationDriver driver = root.AddComponent<EnemyAnimationDriver>();
            SerializedObject driverSo = new SerializedObject(driver);
            driverSo.FindProperty("_animatorComponent").objectReferenceValue = animator;
            driverSo.FindProperty("_healthComponent").objectReferenceValue = health;
            driverSo.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<RakshasaCombatAI>();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }
    }
}
