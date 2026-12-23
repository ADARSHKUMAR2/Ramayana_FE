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
    public static class RavanaCharacterBuilderEditor
    {
        private const string CharacterRoot = "Assets/Art/Characters/Ravana";
        private const string DataPath = CharacterRoot + "/Data/Ravana3DData.bytes";
        private const string TexturesFolder = CharacterRoot + "/Textures";
        private const string MaterialFolder = CharacterRoot + "/Materials";
        private const string MeshesFolder = CharacterRoot + "/Meshes";
        private const string AnimationFolder = CharacterRoot + "/Animations";
        private const string PrefabFolder = "Assets/Prefabs/Enemies";
        private const string PrefabPath = PrefabFolder + "/Ravana_Boss.prefab";
        private const string SwordPrefabPath = PrefabFolder + "/Ravana_Chandrahas.prefab";
        private const string ControllerPath = AnimationFolder + "/Ravana_AnimatorController.controller";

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
            public Dictionary<string, Vector3[]> ScaleTracks;
        }

        [MenuItem("Project Ayodhya/Build Ravana 3D Boss Character")]
        public static void BuildRavanaBossCharacter()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[Project Ayodhya] Missing Ravana 3D data at " + DataPath);
                return;
            }

            EnsureFolders();

            MeshSpec ravanaSpec;
            MeshSpec swordSpec;
            List<AnimSpec> animations;

            using (FileStream fs = File.OpenRead(DataPath))
            using (BinaryReader reader = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(reader.ReadBytes(8));
                if (magic != "RAVN3D01")
                {
                    Debug.LogError("[Project Ayodhya] Invalid Ravana3DData magic: " + magic);
                    return;
                }

                ravanaSpec = ReadMeshSpec(reader);
                swordSpec = ReadMeshSpec(reader);

                int animCount = reader.ReadUInt16();
                animations = new List<AnimSpec>(animCount);
                for (int i = 0; i < animCount; i++)
                {
                    animations.Add(ReadAnimSpec(reader));
                }
            }

            Material[] materials = BuildMaterials();
            Material swordMat = CreateUrpLitMaterial("Ravana_Chandrahas", TexturesFolder + "/Ravana_Chandrahas.png", 0.78f, 0.58f);

            Mesh ravanaMesh = SaveMeshAsset(ravanaSpec, MeshesFolder + "/Ravana_Mesh.asset");
            Mesh swordMesh = SaveMeshAsset(swordSpec, MeshesFolder + "/RavanaChandrahas_Mesh.asset", false);

            GameObject swordPrefab = BuildSwordPrefab(swordMesh, swordMat);
            Dictionary<string, AnimationClip> clipMap = BuildAnimationClips(animations);
            AnimatorController controller = BuildAnimatorController(clipMap);

            GameObject bossPrefab = BuildRavanaPrefab(ravanaSpec, ravanaMesh, materials, swordPrefab, controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = bossPrefab;
            EditorGUIUtility.PingObject(bossPrefab);
            Debug.Log("[Project Ayodhya] Built rigged Ravana (10-head morph + Chandrahas Sword + 10 animations) at " + PrefabPath);
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art/Characters", "Ravana");
            EnsureFolder(CharacterRoot, "Materials");
            EnsureFolder(CharacterRoot, "Meshes");
            EnsureFolder(CharacterRoot, "Animations");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Enemies");
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full)) AssetDatabase.CreateFolder(parent, folderName);
        }

        private static string ReadString(BinaryReader reader)
        {
            int len = reader.ReadUInt16();
            return Encoding.UTF8.GetString(reader.ReadBytes(len));
        }

        private static MeshSpec ReadMeshSpec(BinaryReader reader)
        {
            MeshSpec spec = new MeshSpec { Name = ReadString(reader) };
            int subCount = reader.ReadUInt16();
            spec.SubmeshNames = new string[subCount];
            for (int i = 0; i < subCount; i++) spec.SubmeshNames[i] = ReadString(reader);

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
                for (int k = 0; k < idxCount; k++) tris[k] = (int)reader.ReadUInt32();
                spec.Submeshes[s] = tris;
            }

            int boneCount = reader.ReadUInt16();
            spec.Bones = new BoneSpec[boneCount];
            for (int b = 0; b < boneCount; b++)
            {
                BoneSpec bs = new BoneSpec
                {
                    Name = ReadString(reader),
                    Parent = reader.ReadInt16(),
                    LocalPos = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()),
                    LocalRot = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle())
                };
                float[] m = new float[16];
                for (int i = 0; i < 16; i++) m[i] = reader.ReadSingle();
                bs.InvBindPose = new Matrix4x4(
                    new Vector4(m[0], m[1], m[2], m[3]),
                    new Vector4(m[4], m[5], m[6], m[7]),
                    new Vector4(m[8], m[9], m[10], m[11]),
                    new Vector4(m[12], m[13], m[14], m[15]));
                spec.Bones[b] = bs;
            }
            return spec;
        }

        private static AnimSpec ReadAnimSpec(BinaryReader reader)
        {
            AnimSpec anim = new AnimSpec
            {
                Name = ReadString(reader),
                Duration = reader.ReadSingle(),
                Loop = reader.ReadByte() != 0
            };

            int frameCount = reader.ReadUInt16();
            anim.Times = new float[frameCount];
            for (int f = 0; f < frameCount; f++) anim.Times[f] = reader.ReadSingle();

            int rotTrackCount = reader.ReadUInt16();
            anim.RotTracks = new Dictionary<string, Quaternion[]>(rotTrackCount);
            for (int i = 0; i < rotTrackCount; i++)
            {
                string path = ReadString(reader);
                Quaternion[] quats = new Quaternion[frameCount];
                for (int f = 0; f < frameCount; f++)
                    quats[f] = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                anim.RotTracks[path] = quats;
            }

            int posTrackCount = reader.ReadUInt16();
            anim.PosTracks = new Dictionary<string, Vector3[]>(posTrackCount);
            for (int i = 0; i < posTrackCount; i++)
            {
                string path = ReadString(reader);
                Vector3[] poss = new Vector3[frameCount];
                for (int f = 0; f < frameCount; f++)
                    poss[f] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                anim.PosTracks[path] = poss;
            }

            int scaleTrackCount = reader.ReadUInt16();
            anim.ScaleTracks = new Dictionary<string, Vector3[]>(scaleTrackCount);
            for (int i = 0; i < scaleTrackCount; i++)
            {
                string path = ReadString(reader);
                Vector3[] scls = new Vector3[frameCount];
                for (int f = 0; f < frameCount; f++)
                    scls[f] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                anim.ScaleTracks[path] = scls;
            }

            return anim;
        }

        private static Material[] BuildMaterials()
        {
            return new[]
            {
                CreateUrpLitMaterial("Ravana_Skin", TexturesFolder + "/Ravana_Skin.png", 0.0f, 0.35f),
                CreateUrpLitMaterial("Ravana_Hair", TexturesFolder + "/Ravana_Hair.png", 0.0f, 0.25f),
                CreateUrpLitMaterial("Ravana_Dhoti", TexturesFolder + "/Ravana_Dhoti.png", 0.06f, 0.45f),
                CreateUrpLitMaterial("Ravana_Cape", TexturesFolder + "/Ravana_Cape.png", 0.04f, 0.38f),
                CreateUrpLitMaterial("Ravana_GoldArmor", TexturesFolder + "/Ravana_GoldArmor.png", 0.84f, 0.72f),
            };
        }

        private static Material CreateUrpLitMaterial(string matName, string texPath, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string matPath = MaterialFolder + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = shader;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            mat.color = Color.white;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh SaveMeshAsset(MeshSpec spec, string assetPath, bool skinned = true)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            Mesh mesh = existing != null ? existing : new Mesh();
            mesh.Clear(false);
            mesh.name = spec.Name;
            mesh.vertices = spec.Positions;
            mesh.normals = spec.Normals;
            mesh.uv = spec.UVs;
            mesh.subMeshCount = spec.Submeshes.Length;
            for (int s = 0; s < spec.Submeshes.Length; s++) mesh.SetTriangles(spec.Submeshes[s], s);

            // Chandrahas follows the hand socket through its transform alone.
            Matrix4x4[] bindPoses = new Matrix4x4[skinned ? spec.Bones.Length : 0];
            for (int b = 0; b < bindPoses.Length; b++) bindPoses[b] = spec.Bones[b].InvBindPose;
            mesh.bindposes = bindPoses;
            if (skinned) mesh.boneWeights = spec.Weights;
            else mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            if (existing == null) AssetDatabase.CreateAsset(mesh, assetPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static GameObject BuildSwordPrefab(Mesh swordMesh, Material mat)
        {
            GameObject go = new GameObject("Ravana_Chandrahas");
            go.AddComponent<MeshFilter>().sharedMesh = swordMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, SwordPrefabPath);
            Object.DestroyImmediate(go);
            return saved;
        }

        private static Dictionary<string, AnimationClip> BuildAnimationClips(List<AnimSpec> animations)
        {
            Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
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
                    Keyframe[] kx = new Keyframe[anim.Times.Length];
                    Keyframe[] ky = new Keyframe[anim.Times.Length];
                    Keyframe[] kz = new Keyframe[anim.Times.Length];
                    Keyframe[] kw = new Keyframe[anim.Times.Length];
                    for (int f = 0; f < anim.Times.Length; f++)
                    {
                        float t = anim.Times[f];
                        Quaternion q = kvp.Value[f];
                        kx[f] = new Keyframe(t, q.x);
                        ky[f] = new Keyframe(t, q.y);
                        kz[f] = new Keyframe(t, q.z);
                        kw[f] = new Keyframe(t, q.w);
                    }
                    clip.SetCurve(kvp.Key, typeof(Transform), "localRotation.x", new AnimationCurve(kx));
                    clip.SetCurve(kvp.Key, typeof(Transform), "localRotation.y", new AnimationCurve(ky));
                    clip.SetCurve(kvp.Key, typeof(Transform), "localRotation.z", new AnimationCurve(kz));
                    clip.SetCurve(kvp.Key, typeof(Transform), "localRotation.w", new AnimationCurve(kw));
                }

                foreach (KeyValuePair<string, Vector3[]> kvp in anim.PosTracks)
                {
                    Keyframe[] kx = new Keyframe[anim.Times.Length];
                    Keyframe[] ky = new Keyframe[anim.Times.Length];
                    Keyframe[] kz = new Keyframe[anim.Times.Length];
                    for (int f = 0; f < anim.Times.Length; f++)
                    {
                        float t = anim.Times[f];
                        Vector3 p = kvp.Value[f];
                        kx[f] = new Keyframe(t, p.x);
                        ky[f] = new Keyframe(t, p.y);
                        kz[f] = new Keyframe(t, p.z);
                    }
                    clip.SetCurve(kvp.Key, typeof(Transform), "localPosition.x", new AnimationCurve(kx));
                    clip.SetCurve(kvp.Key, typeof(Transform), "localPosition.y", new AnimationCurve(ky));
                    clip.SetCurve(kvp.Key, typeof(Transform), "localPosition.z", new AnimationCurve(kz));
                }

                foreach (KeyValuePair<string, Vector3[]> kvp in anim.ScaleTracks)
                {
                    Keyframe[] kx = new Keyframe[anim.Times.Length];
                    Keyframe[] ky = new Keyframe[anim.Times.Length];
                    Keyframe[] kz = new Keyframe[anim.Times.Length];
                    for (int f = 0; f < anim.Times.Length; f++)
                    {
                        float t = anim.Times[f];
                        Vector3 s = kvp.Value[f];
                        kx[f] = new Keyframe(t, s.x);
                        ky[f] = new Keyframe(t, s.y);
                        kz[f] = new Keyframe(t, s.z);
                    }
                    clip.SetCurve(kvp.Key, typeof(Transform), "localScale.x", new AnimationCurve(kx));
                    clip.SetCurve(kvp.Key, typeof(Transform), "localScale.y", new AnimationCurve(ky));
                    clip.SetCurve(kvp.Key, typeof(Transform), "localScale.z", new AnimationCurve(kz));
                }

                clip.EnsureQuaternionContinuity();
                SerializedObject clipSo = new SerializedObject(clip);
                SerializedProperty settings = clipSo.FindProperty("m_AnimationClipSettings");
                if (settings != null)
                {
                    settings.FindPropertyRelative("m_LoopTime").boolValue = anim.Loop;
                    clipSo.ApplyModifiedPropertiesWithoutUndo();
                }

                if (existing == null) AssetDatabase.CreateAsset(clip, clipPath);
                else EditorUtility.SetDirty(clip);
                clips[anim.Name] = clip;
            }
            return clips;
        }

        private static AnimatorController BuildAnimatorController(Dictionary<string, AnimationClip> clips)
        {
            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsTenHeads", AnimatorControllerParameterType.Bool);
            controller.AddParameter("AttackSword", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackMagic", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;

            AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "MoveSpeed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips["Ravana_Idle"], 0f);
            tree.AddChild(clips["Ravana_Walk"], 0.5f);
            tree.AddChild(clips["Ravana_Run"], 1.0f);
            rootSm.defaultState = locomotionState;

            AnimatorState singleToTen = rootSm.AddState("SingleToTen");
            singleToTen.motion = clips["Ravana_SingleToTen"];
            AnimatorState idleTenHeads = rootSm.AddState("Idle_TenHeads");
            idleTenHeads.motion = clips["Ravana_Idle_TenHeads"];
            AnimatorState tenToSingle = rootSm.AddState("TenToSingle");
            tenToSingle.motion = clips["Ravana_TenToSingle"];

            AnimatorState attackSword = rootSm.AddState("AttackSword");
            attackSword.motion = clips["Ravana_Attack_Sword"];
            AnimatorState attackMagic = rootSm.AddState("AttackMagic");
            attackMagic.motion = clips["Ravana_Attack_Magic"];
            AnimatorState hitState = rootSm.AddState("Hit");
            hitState.motion = clips["Ravana_Hit"];
            AnimatorState dieState = rootSm.AddState("Die");
            dieState.motion = clips["Ravana_Die"];

            // 1 Face <-> 10 Faces state transitions
            AnimatorStateTransition toTen = locomotionState.AddTransition(singleToTen);
            toTen.AddCondition(AnimatorConditionMode.If, 0f, "IsTenHeads");
            toTen.hasExitTime = false;
            toTen.duration = 0.12f;

            AnimatorStateTransition settleTen = singleToTen.AddTransition(idleTenHeads);
            settleTen.hasExitTime = true;
            settleTen.exitTime = 0.95f;
            settleTen.duration = 0.10f;

            AnimatorStateTransition backSingle = idleTenHeads.AddTransition(tenToSingle);
            backSingle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsTenHeads");
            backSingle.hasExitTime = false;
            backSingle.duration = 0.12f;

            AnimatorStateTransition settleSingle = tenToSingle.AddTransition(locomotionState);
            settleSingle.hasExitTime = true;
            settleSingle.exitTime = 0.95f;
            settleSingle.duration = 0.12f;

            // Attacks, Hit & Die transitions
            AnimatorStateTransition anySword = rootSm.AddAnyStateTransition(attackSword);
            anySword.AddCondition(AnimatorConditionMode.If, 0f, "AttackSword");
            anySword.duration = 0.08f;
            AnimatorStateTransition swordDone = attackSword.AddTransition(locomotionState);
            swordDone.hasExitTime = true;
            swordDone.exitTime = 0.92f;
            swordDone.duration = 0.14f;

            AnimatorStateTransition anyMagic = rootSm.AddAnyStateTransition(attackMagic);
            anyMagic.AddCondition(AnimatorConditionMode.If, 0f, "AttackMagic");
            anyMagic.duration = 0.08f;
            AnimatorStateTransition magicDone = attackMagic.AddTransition(idleTenHeads);
            magicDone.hasExitTime = true;
            magicDone.exitTime = 0.92f;
            magicDone.duration = 0.14f;

            AnimatorStateTransition anyHit = rootSm.AddAnyStateTransition(hitState);
            anyHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            anyHit.duration = 0.06f;
            AnimatorStateTransition hitDone = hitState.AddTransition(locomotionState);
            hitDone.hasExitTime = true;
            hitDone.exitTime = 0.90f;
            hitDone.duration = 0.12f;

            AnimatorStateTransition anyDie = rootSm.AddAnyStateTransition(dieState);
            anyDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            anyDie.duration = 0.10f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static GameObject BuildRavanaPrefab(
            MeshSpec spec, Mesh mesh, Material[] materials, GameObject swordPrefab, AnimatorController controller)
        {
            GameObject root = new GameObject("Ravana_Boss");
            Transform[] boneTransforms = new Transform[spec.Bones.Length];
            for (int i = 0; i < spec.Bones.Length; i++)
            {
                BoneSpec bs = spec.Bones[i];
                GameObject boneGo = new GameObject(bs.Name);
                Transform parent = bs.Parent >= 0 ? boneTransforms[bs.Parent] : root.transform;
                boneGo.transform.SetParent(parent, false);
                boneGo.transform.localPosition = bs.LocalPos;
                boneGo.transform.localRotation = bs.LocalRot;
                boneTransforms[i] = boneGo.transform;
            }

            SkinnedMeshRenderer smr = root.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.sharedMaterials = materials;
            smr.bones = boneTransforms;
            smr.rootBone = boneTransforms[0];

            Transform swordSocket = System.Array.Find(boneTransforms, b => b.name == "SwordHandSocket");
            if (swordSocket != null && swordPrefab != null)
            {
                GameObject sw = (GameObject)PrefabUtility.InstantiatePrefab(swordPrefab, swordSocket);
                sw.name = "Chandrahas_Sword";
            }

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = AvatarBuilder.BuildGenericAvatar(root, "Hips");

            CharacterController cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1.04f, 0f);
            cc.height = 2.08f;
            cc.radius = 0.45f;

            Health health = root.AddComponent<Health>();
            SerializedObject hSo = new SerializedObject(health);
            hSo.FindProperty("_maximumHealth").floatValue = 500f;
            hSo.FindProperty("_defeatBehaviour").enumValueIndex = (int)DefeatBehaviour.None;
            hSo.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<RavanaAnimationDriver>();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }
    }
}
