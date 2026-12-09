using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Source.Combat;

namespace Source.Editor
{
    public static class LakshmanaCharacterBuilderEditor
    {
        private const string DataPath = "Assets/Art/Characters/Lakshmana/Data/Lakshmana3DData.bytes";
        private const string TexturesFolder = "Assets/Art/Characters/Lakshmana/Textures";
        private const string MaterialsFolder = "Assets/Art/Characters/Lakshmana/Materials";
        private const string MeshesFolder = "Assets/Art/Characters/Lakshmana/Meshes";
        private const string AnimationsFolder = "Assets/Art/Characters/Lakshmana/Animations";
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

        [MenuItem("Project Ayodhya/Build Lakshmana 3D Character & Weapons")]
        public static void BuildLakshmanaAssetsAndPrefabs()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[Project Ayodhya] Missing 3D data file at " + DataPath);
                return;
            }

            EnsureFolders();

            MeshSpec charSpec;
            MeshSpec bowSpec;
            MeshSpec arrowSpec;
            MeshSpec quiverSpec;
            List<AnimSpec> animations;

            using (FileStream fs = File.OpenRead(DataPath))
            using (BinaryReader reader = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(reader.ReadBytes(8));
                if (magic != "LAKS3D01")
                {
                    Debug.LogError("[Project Ayodhya] Invalid Lakshmana3DData magic header: " + magic);
                    return;
                }

                charSpec = ReadMeshSpec(reader);
                bowSpec = ReadMeshSpec(reader);
                arrowSpec = ReadMeshSpec(reader);
                quiverSpec = ReadMeshSpec(reader);

                int animCount = reader.ReadUInt16();
                animations = new List<AnimSpec>(animCount);
                for (int i = 0; i < animCount; i++)
                {
                    animations.Add(ReadAnimSpec(reader));
                }
            }

            Material[] charMaterials = BuildLakshmanaMaterials();
            Material propsMaterial = CreateUrpLitMaterial("Lakshmana_Props", TexturesFolder + "/Lakshmana_Props.png", 0.35f, 0.52f);

            Mesh charMesh = SaveMeshAsset(charSpec, MeshesFolder + "/Lakshmana_Mesh.asset");
            Mesh bowMesh = SaveMeshAsset(bowSpec, MeshesFolder + "/LakshmanaBow_Mesh.asset");
            Mesh arrowMesh = SaveMeshAsset(arrowSpec, MeshesFolder + "/LakshmanaArrow_Mesh.asset");
            Mesh quiverMesh = SaveMeshAsset(quiverSpec, MeshesFolder + "/LakshmanaQuiver_Mesh.asset");

            GameObject bowPrefab = BuildBowPrefab(bowSpec, bowMesh, propsMaterial);
            BuildArrowPrefab(arrowMesh, propsMaterial);
            GameObject quiverPrefab = BuildQuiverPrefab(quiverMesh, propsMaterial);

            Dictionary<string, AnimationClip> clipMap = BuildAnimationClips(animations);
            AnimatorController controller = BuildAnimatorController(clipMap);

            BuildLakshmanaCharacterPrefab(
                charSpec,
                charMesh,
                charMaterials,
                arrowMesh,
                propsMaterial,
                bowPrefab,
                quiverPrefab,
                controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Project Ayodhya] Built Lord Lakshmana 3D character, Bow, Arrow, Quiver, Avatars, and 8 Animations successfully.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art/Characters/Lakshmana", "Materials");
            EnsureFolder("Assets/Art/Characters/Lakshmana", "Meshes");
            EnsureFolder("Assets/Art/Characters/Lakshmana", "Animations");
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
            byte[] bytes = reader.ReadBytes(len);
            return Encoding.UTF8.GetString(bytes);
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

        private static Material[] BuildLakshmanaMaterials()
        {
            return new[]
            {
                CreateUrpLitMaterial("Lakshmana_Skin", TexturesFolder + "/Lakshmana_Skin.png", 0.0f, 0.34f),
                CreateUrpLitMaterial("Lakshmana_Hair", TexturesFolder + "/Lakshmana_Hair.png", 0.0f, 0.25f),
                CreateUrpLitMaterial("Lakshmana_Dhoti", TexturesFolder + "/Lakshmana_Dhoti.png", 0.05f, 0.42f),
                CreateUrpLitMaterial("Lakshmana_Angavastram", TexturesFolder + "/Lakshmana_Angavastram.png", 0.0f, 0.30f),
                CreateUrpLitMaterial("Lakshmana_Ornaments", TexturesFolder + "/Lakshmana_Ornaments.png", 0.48f, 0.56f),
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

        private static GameObject BuildBowPrefab(MeshSpec bowSpec, Mesh bowMesh, Material propsMaterial)
        {
            GameObject root = new GameObject("Lakshmana_Bow");
            Transform[] bones = InstantiateBoneHierarchy(root.transform, bowSpec.Bones);

            GameObject meshObj = new GameObject("LakshmanaBow_Mesh");
            meshObj.transform.SetParent(root.transform, false);
            SkinnedMeshRenderer smr = meshObj.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = bowMesh;
            smr.sharedMaterial = propsMaterial;
            smr.bones = bones;
            smr.rootBone = bones[0];
            smr.updateWhenOffscreen = true;

            string prefabPath = PrefabsFolder + "/Lakshmana_Bow.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static Projectile BuildArrowPrefab(Mesh arrowMesh, Material propsMaterial)
        {
            GameObject root = new GameObject("Lakshmana_Arrow");
            MeshFilter mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = arrowMesh;
            MeshRenderer mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = propsMaterial;

            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.isTrigger = true;
            collider.direction = 2;
            collider.radius = 0.03f;
            collider.height = 0.90f;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            root.AddComponent<Projectile>();

            string prefabPath = PrefabsFolder + "/Lakshmana_Arrow.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<Projectile>();
        }

        private static GameObject BuildQuiverPrefab(Mesh quiverMesh, Material propsMaterial)
        {
            GameObject root = new GameObject("Lakshmana_Quiver");
            MeshFilter mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = quiverMesh;
            MeshRenderer mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = propsMaterial;

            string prefabPath = PrefabsFolder + "/Lakshmana_Quiver.prefab";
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
            string controllerPath = AnimationsFolder + "/Lakshmana_AnimatorController.controller";
            if (File.Exists(controllerPath))
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsAiming", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Shoot", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Defeat", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("IsNamaste", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;

            AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree locomotionTree, 0);
            locomotionTree.blendType = BlendTreeType.Simple1D;
            locomotionTree.blendParameter = "MoveSpeed";
            locomotionTree.useAutomaticThresholds = false;
            locomotionTree.AddChild(clips["Lakshmana_Idle"], 0f);
            locomotionTree.AddChild(clips["Lakshmana_Walk"], 0.5f);
            locomotionTree.AddChild(clips["Lakshmana_Run"], 1.0f);
            rootSm.defaultState = locomotionState;

            AnimatorState aimState = rootSm.AddState("Aim");
            aimState.motion = clips["Lakshmana_Aim"];

            AnimatorState shootState = rootSm.AddState("Shoot");
            shootState.motion = clips["Lakshmana_Shoot"];

            AnimatorState jumpState = rootSm.AddState("Jump");
            jumpState.motion = clips["Lakshmana_Jump"];

            AnimatorState hitState = rootSm.AddState("Hit");
            hitState.motion = clips["Lakshmana_Hit"];

            AnimatorState defeatState = rootSm.AddState("Defeat");
            defeatState.motion = clips["Lakshmana_Defeat"];

            if (clips.ContainsKey("Lakshmana_Namaste"))
            {
                AnimatorState namasteState = rootSm.AddState("Namaste");
                namasteState.motion = clips["Lakshmana_Namaste"];

                AnimatorStateTransition toNamaste = locomotionState.AddTransition(namasteState);
                toNamaste.AddCondition(AnimatorConditionMode.If, 0f, "IsNamaste");
                toNamaste.hasExitTime = false;
                toNamaste.duration = 0.22f;

                AnimatorStateTransition namasteToLoco = namasteState.AddTransition(locomotionState);
                namasteToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsNamaste");
                namasteToLoco.hasExitTime = false;
                namasteToLoco.duration = 0.22f;
            }

            AnimatorStateTransition toAim = locomotionState.AddTransition(aimState);
            toAim.AddCondition(AnimatorConditionMode.If, 0f, "IsAiming");
            toAim.hasExitTime = false;
            toAim.duration = 0.14f;

            AnimatorStateTransition aimToLoco = aimState.AddTransition(locomotionState);
            aimToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAiming");
            aimToLoco.hasExitTime = false;
            aimToLoco.duration = 0.16f;

            AnimatorStateTransition aimToShoot = aimState.AddTransition(shootState);
            aimToShoot.AddCondition(AnimatorConditionMode.If, 0f, "Shoot");
            aimToShoot.hasExitTime = false;
            aimToShoot.duration = 0.04f;

            AnimatorStateTransition shootToAim = shootState.AddTransition(aimState);
            shootToAim.AddCondition(AnimatorConditionMode.If, 0f, "IsAiming");
            shootToAim.hasExitTime = true;
            shootToAim.exitTime = 0.88f;
            shootToAim.duration = 0.08f;

            AnimatorStateTransition shootToLoco = shootState.AddTransition(locomotionState);
            shootToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAiming");
            shootToLoco.hasExitTime = true;
            shootToLoco.exitTime = 0.88f;
            shootToLoco.duration = 0.12f;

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

            AnimatorStateTransition anyHit = rootSm.AddAnyStateTransition(hitState);
            anyHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            anyHit.hasExitTime = false;
            anyHit.duration = 0.06f;

            AnimatorStateTransition hitToLoco = hitState.AddTransition(locomotionState);
            hitToLoco.hasExitTime = true;
            hitToLoco.exitTime = 0.85f;
            hitToLoco.duration = 0.12f;

            AnimatorStateTransition anyDefeat = rootSm.AddAnyStateTransition(defeatState);
            anyDefeat.AddCondition(AnimatorConditionMode.If, 0f, "Defeat");
            anyDefeat.hasExitTime = false;
            anyDefeat.duration = 0.10f;
            anyDefeat.canTransitionToSelf = false;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Avatar BuildAndSaveAvatars(GameObject root)
        {
            Avatar genericAvatar = AvatarBuilder.BuildGenericAvatar(root, "");
            genericAvatar.name = "Lakshmana_GenericAvatar";
            SaveOrReplaceAsset(genericAvatar, AnimationsFolder + "/Lakshmana_GenericAvatar.asset");

            HumanDescription desc = CreateHumanDescription(root);
            Avatar humanoidAvatar = AvatarBuilder.BuildHumanAvatar(root, desc);
            humanoidAvatar.name = "Lakshmana_HumanoidAvatar";
            SaveOrReplaceAsset(humanoidAvatar, AnimationsFolder + "/Lakshmana_HumanoidAvatar.asset");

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

        private static void BuildLakshmanaCharacterPrefab(
            MeshSpec charSpec,
            Mesh charMesh,
            Material[] charMaterials,
            Mesh arrowMesh,
            Material propsMaterial,
            GameObject bowPrefab,
            GameObject quiverPrefab,
            AnimatorController controller)
        {
            GameObject root = new GameObject("Lakshmana_Character");

            CharacterController cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.height = 1.88f;
            cc.radius = 0.35f;

            Transform[] boneTransforms = InstantiateBoneHierarchy(root.transform, charSpec.Bones);
            Dictionary<string, Transform> boneByName = new Dictionary<string, Transform>(boneTransforms.Length);
            foreach (Transform bt in boneTransforms)
            {
                boneByName[bt.name] = bt;
            }

            GameObject meshObj = new GameObject("Lakshmana_Mesh");
            meshObj.transform.SetParent(root.transform, false);
            SkinnedMeshRenderer smr = meshObj.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = charMesh;
            smr.sharedMaterials = charMaterials;
            smr.bones = boneTransforms;
            smr.rootBone = boneByName["Hips"];
            smr.updateWhenOffscreen = true;

            GameObject bowInstance = (GameObject)PrefabUtility.InstantiatePrefab(bowPrefab);
            bowInstance.name = "Lakshmana_Bow";
            bowInstance.transform.SetParent(boneByName["BowHandSocket"], false);
            bowInstance.transform.localPosition = Vector3.zero;
            bowInstance.transform.localRotation = Quaternion.identity;

            GameObject quiverInstance = (GameObject)PrefabUtility.InstantiatePrefab(quiverPrefab);
            quiverInstance.name = "Lakshmana_Quiver";
            quiverInstance.transform.SetParent(boneByName["QuiverBackSocket"], false);
            quiverInstance.transform.localPosition = Vector3.zero;
            quiverInstance.transform.localRotation = Quaternion.identity;

            GameObject nockedArrow = new GameObject("NockedArrowVisual");
            nockedArrow.transform.SetParent(root.transform, false);
            nockedArrow.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
            nockedArrow.AddComponent<MeshRenderer>().sharedMaterial = propsMaterial;
            nockedArrow.SetActive(false);

            GameObject arrowSpawnPoint = new GameObject("ArrowSpawnPoint");
            arrowSpawnPoint.transform.SetParent(root.transform, false);
            arrowSpawnPoint.transform.localPosition = new Vector3(0.15f, 1.42f, 0.72f);

            Avatar genericAvatar = BuildAndSaveAvatars(root);
            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = genericAvatar;
            animator.applyRootMotion = false;

            string prefabPath = PrefabsFolder + "/Lakshmana_Character.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }
    }
}
