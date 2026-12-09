using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
using Source.Combat;
using Source.Player;

namespace Source.Editor
{
    public static class RamaCharacterBuilderEditor
    {
        private const string DataPath = "Assets/Art/Characters/Rama/Data/Rama3DData.bytes";
        private const string TexturesFolder = "Assets/Art/Characters/Rama/Textures";
        private const string MaterialsFolder = "Assets/Art/Characters/Rama/Materials";
        private const string MeshesFolder = "Assets/Art/Characters/Rama/Meshes";
        private const string AnimationsFolder = "Assets/Art/Characters/Rama/Animations";
        private const string PrefabsFolder = "Assets/Prefabs/Player";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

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

        [MenuItem("Project Ayodhya/Build Rama 3D Character & Weapons")]
        public static void BuildRamaAssetsAndPrefabs()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[Project Ayodhya] Missing 3D data file at " + DataPath);
                return;
            }

            EnsureFolders();

            MeshSpec ramaSpec;
            MeshSpec bowSpec;
            MeshSpec arrowSpec;
            MeshSpec quiverSpec;
            List<AnimSpec> animations;

            using (FileStream fs = File.OpenRead(DataPath))
            using (BinaryReader reader = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(reader.ReadBytes(8));
                if (magic != "RAMA3D01")
                {
                    Debug.LogError("[Project Ayodhya] Invalid Rama3DData magic header: " + magic);
                    return;
                }

                ramaSpec = ReadMeshSpec(reader);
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

            Material[] ramaMaterials = BuildRamaMaterials();
            Material propsMaterial = CreateUrpLitMaterial("Rama_Props", TexturesFolder + "/Rama_Props.png", 0.35f, 0.52f);

            Mesh ramaMesh = SaveMeshAsset(ramaSpec, MeshesFolder + "/Rama_Mesh.asset");
            Mesh bowMesh = SaveMeshAsset(bowSpec, MeshesFolder + "/KodandaBow_Mesh.asset");
            Mesh arrowMesh = SaveMeshAsset(arrowSpec, MeshesFolder + "/RamaArrow_Mesh.asset");
            Mesh quiverMesh = SaveMeshAsset(quiverSpec, MeshesFolder + "/RamaQuiver_Mesh.asset");

            GameObject bowPrefab = BuildBowPrefab(bowSpec, bowMesh, propsMaterial);
            Projectile arrowPrefab = BuildArrowPrefab(arrowMesh, propsMaterial);
            GameObject quiverPrefab = BuildQuiverPrefab(quiverMesh, propsMaterial);

            Dictionary<string, AnimationClip> clipMap = BuildAnimationClips(animations);
            AnimatorController controller = BuildAnimatorController(clipMap);

            BuildRamaCharacterPrefab(
                ramaSpec,
                ramaMesh,
                ramaMaterials,
                arrowMesh,
                propsMaterial,
                bowPrefab,
                arrowPrefab,
                quiverPrefab,
                controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Project Ayodhya] Built Lord Rama 3D character, Kodanda Bow, Arrow, Quiver, Avatars, and 8 Animations successfully.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art/Characters/Rama", "Materials");
            EnsureFolder("Assets/Art/Characters/Rama", "Meshes");
            EnsureFolder("Assets/Art/Characters/Rama", "Animations");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Player");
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

        private static Material[] BuildRamaMaterials()
        {
            return new[]
            {
                CreateUrpLitMaterial("Rama_Skin", TexturesFolder + "/Rama_Skin.png", 0.0f, 0.34f),
                CreateUrpLitMaterial("Rama_Hair", TexturesFolder + "/Rama_Hair.png", 0.0f, 0.25f),
                CreateUrpLitMaterial("Rama_Dhoti", TexturesFolder + "/Rama_Dhoti.png", 0.05f, 0.42f),
                CreateUrpLitMaterial("Rama_Angavastram", TexturesFolder + "/Rama_Angavastram.png", 0.0f, 0.30f),
                CreateUrpLitMaterial("Rama_GoldOrnaments", TexturesFolder + "/Rama_Ornaments.png", 0.78f, 0.68f),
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
            GameObject root = new GameObject("Kodanda_Bow");
            Transform[] bones = InstantiateBoneHierarchy(root.transform, bowSpec.Bones);

            GameObject meshObj = new GameObject("KodandaBow_Mesh");
            meshObj.transform.SetParent(root.transform, false);
            SkinnedMeshRenderer smr = meshObj.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = bowMesh;
            smr.sharedMaterial = propsMaterial;
            smr.bones = bones;
            smr.rootBone = bones[0];
            smr.updateWhenOffscreen = true;

            string prefabPath = PrefabsFolder + "/Kodanda_Bow.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static Projectile BuildArrowPrefab(Mesh arrowMesh, Material propsMaterial)
        {
            GameObject root = new GameObject("Rama_Arrow");
            MeshFilter mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = arrowMesh;
            MeshRenderer mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = propsMaterial;

            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.isTrigger = true;
            collider.direction = 2; // Z-axis aligned with arrow shaft
            collider.radius = 0.03f;
            collider.height = 0.90f;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            Projectile projectile = root.AddComponent<Projectile>();

            string prefabPath = PrefabsFolder + "/Rama_Arrow.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<Projectile>();
        }

        private static GameObject BuildQuiverPrefab(Mesh quiverMesh, Material propsMaterial)
        {
            GameObject root = new GameObject("Rama_Quiver");
            MeshFilter mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = quiverMesh;
            MeshRenderer mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = propsMaterial;

            string prefabPath = PrefabsFolder + "/Rama_Quiver.prefab";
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
            string controllerPath = AnimationsFolder + "/Rama_AnimatorController.controller";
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

            // Locomotion 1D BlendTree (Idle -> Walk -> Run)
            AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree locomotionTree, 0);
            locomotionTree.blendType = BlendTreeType.Simple1D;
            locomotionTree.blendParameter = "MoveSpeed";
            locomotionTree.useAutomaticThresholds = false;
            locomotionTree.AddChild(clips["Rama_Idle"], 0f);
            locomotionTree.AddChild(clips["Rama_Walk"], 0.5f);
            locomotionTree.AddChild(clips["Rama_Run"], 1.0f);

            // Rama_Walk.anim knee-bend phase is inverted, so play it in reverse to walk forward cleanly.
            ChildMotion[] locomotionChildren = locomotionTree.children;
            for (int i = 0; i < locomotionChildren.Length; i++)
            {
                if (locomotionChildren[i].motion == clips["Rama_Walk"])
                {
                    locomotionChildren[i].timeScale = -1f;
                }
            }
            locomotionTree.children = locomotionChildren;
            rootSm.defaultState = locomotionState;

            AnimatorState aimState = rootSm.AddState("Aim");
            aimState.motion = clips["Rama_Aim"];

            AnimatorState shootState = rootSm.AddState("Shoot");
            shootState.motion = clips["Rama_Shoot"];

            AnimatorState jumpState = rootSm.AddState("Jump");
            jumpState.motion = clips["Rama_Jump"];

            AnimatorState hitState = rootSm.AddState("Hit");
            hitState.motion = clips["Rama_Hit"];

            AnimatorState defeatState = rootSm.AddState("Defeat");
            defeatState.motion = clips["Rama_Defeat"];

            if (clips.ContainsKey("Rama_Namaste"))
            {
                AnimatorState namasteState = rootSm.AddState("Namaste");
                namasteState.motion = clips["Rama_Namaste"];

                AnimatorStateTransition toNamaste = locomotionState.AddTransition(namasteState);
                toNamaste.AddCondition(AnimatorConditionMode.If, 0f, "IsNamaste");
                toNamaste.hasExitTime = false;
                toNamaste.duration = 0.22f;

                AnimatorStateTransition namasteToLoco = namasteState.AddTransition(locomotionState);
                namasteToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsNamaste");
                namasteToLoco.hasExitTime = false;
                namasteToLoco.duration = 0.22f;
            }

            // Locomotion <-> Aim
            AnimatorStateTransition toAim = locomotionState.AddTransition(aimState);
            toAim.AddCondition(AnimatorConditionMode.If, 0f, "IsAiming");
            toAim.hasExitTime = false;
            toAim.duration = 0.14f;

            AnimatorStateTransition aimToLoco = aimState.AddTransition(locomotionState);
            aimToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAiming");
            aimToLoco.hasExitTime = false;
            aimToLoco.duration = 0.16f;

            // Aim -> Shoot -> Aim / Locomotion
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

        private static Avatar BuildAndSaveAvatars(GameObject ramaRoot, BoneSpec[] bones, out Avatar humanoidAvatar)
        {
            Avatar genericAvatar = AvatarBuilder.BuildGenericAvatar(ramaRoot, "");
            genericAvatar.name = "Rama_GenericAvatar";
            SaveOrReplaceAsset(genericAvatar, AnimationsFolder + "/Rama_GenericAvatar.asset");

            HumanDescription desc = CreateHumanDescription(ramaRoot, bones);
            humanoidAvatar = AvatarBuilder.BuildHumanAvatar(ramaRoot, desc);
            humanoidAvatar.name = "Rama_HumanoidAvatar";
            SaveOrReplaceAsset(humanoidAvatar, AnimationsFolder + "/Rama_HumanoidAvatar.asset");

            return genericAvatar;
        }

        private static void SaveOrReplaceAsset(UnityEngine.Object asset, string path)
        {
            UnityEngine.Object existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(asset, path);
        }

        private static HumanDescription CreateHumanDescription(GameObject root, BoneSpec[] bones)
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
                HumanBone hb = new HumanBone
                {
                    boneName = kvp.Key,
                    humanName = kvp.Value,
                    limit = new HumanLimit { useDefaultValues = true }
                };
                humanBones.Add(hb);
            }

            List<SkeletonBone> skeletonBones = new List<SkeletonBone>();
            Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in allTransforms)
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

        private static void BuildRamaCharacterPrefab(
            MeshSpec ramaSpec,
            Mesh ramaMesh,
            Material[] ramaMaterials,
            Mesh arrowMesh,
            Material propsMaterial,
            GameObject bowPrefab,
            Projectile arrowPrefab,
            GameObject quiverPrefab,
            AnimatorController controller)
        {
            GameObject rama = new GameObject("Rama_Character");
            rama.tag = "Player";

            CharacterController cc = rama.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.height = 1.88f;
            cc.radius = 0.35f;

            // Build bone hierarchy directly under root so Animator paths ("Hips/...") match clips 1:1
            Transform[] boneTransforms = InstantiateBoneHierarchy(rama.transform, ramaSpec.Bones);
            Dictionary<string, Transform> boneByName = new Dictionary<string, Transform>(boneTransforms.Length);
            foreach (Transform bt in boneTransforms)
            {
                boneByName[bt.name] = bt;
            }

            GameObject meshObj = new GameObject("Rama_Mesh");
            meshObj.transform.SetParent(rama.transform, false);
            SkinnedMeshRenderer smr = meshObj.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = ramaMesh;
            smr.sharedMaterials = ramaMaterials;
            smr.bones = boneTransforms;
            smr.rootBone = boneByName["Hips"];
            smr.updateWhenOffscreen = true;

            // Attach separate 3D Kodanda Bow prefab into LeftHand BowHandSocket
            GameObject bowInstance = (GameObject)PrefabUtility.InstantiatePrefab(bowPrefab);
            bowInstance.name = "Kodanda_Bow";
            bowInstance.transform.SetParent(boneByName["BowHandSocket"], false);
            bowInstance.transform.localPosition = Vector3.zero;
            bowInstance.transform.localRotation = Quaternion.identity;

            Transform bowRoot = bowInstance.transform.Find("Bow_Root");
            Transform bowStringMid = bowRoot != null ? bowRoot.Find("Bow_StringMid") : null;

            // Attach separate 3D Quiver prefab into QuiverBackSocket
            GameObject quiverInstance = (GameObject)PrefabUtility.InstantiatePrefab(quiverPrefab);
            quiverInstance.name = "Rama_Quiver";
            quiverInstance.transform.SetParent(boneByName["QuiverBackSocket"], false);
            quiverInstance.transform.localPosition = Vector3.zero;
            quiverInstance.transform.localRotation = Quaternion.identity;

            // Nocked visual arrow (aligned dynamically between Bow_StringMid and Bow_Root when aiming)
            GameObject nockedArrow = new GameObject("NockedArrowVisual");
            nockedArrow.transform.SetParent(rama.transform, false);
            nockedArrow.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
            nockedArrow.AddComponent<MeshRenderer>().sharedMaterial = propsMaterial;
            nockedArrow.SetActive(false);

            // Projectile spawn point
            GameObject arrowSpawnPoint = new GameObject("ArrowSpawnPoint");
            arrowSpawnPoint.transform.SetParent(rama.transform, false);
            arrowSpawnPoint.transform.localPosition = new Vector3(0.15f, 1.42f, 0.72f);

            // Avatars & Animator
            Avatar genericAvatar = BuildAndSaveAvatars(rama, ramaSpec.Bones, out Avatar _);
            Animator animator = rama.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = genericAvatar;
            animator.applyRootMotion = false;

            // Gameplay Components matching PrototypeSetupEditor.cs
            InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);

            PlayerController playerController = rama.AddComponent<PlayerController>();
            SerializedObject pcSo = new SerializedObject(playerController);
            pcSo.FindProperty("_inputActions").objectReferenceValue = inputActions;
            pcSo.ApplyModifiedPropertiesWithoutUndo();

            ProjectilePool projectilePool = rama.AddComponent<ProjectilePool>();
            SerializedObject poolSo = new SerializedObject(projectilePool);
            poolSo.FindProperty("_projectilePrefab").objectReferenceValue = arrowPrefab;
            poolSo.ApplyModifiedPropertiesWithoutUndo();

            PlayerCombat playerCombat = rama.AddComponent<PlayerCombat>();
            SerializedObject combatSo = new SerializedObject(playerCombat);
            combatSo.FindProperty("_projectilePool").objectReferenceValue = projectilePool;
            combatSo.FindProperty("_arrowPrefab").objectReferenceValue = arrowPrefab;
            combatSo.FindProperty("_arrowSpawnPoint").objectReferenceValue = arrowSpawnPoint.transform;
            combatSo.FindProperty("_inputActions").objectReferenceValue = inputActions;
            combatSo.ApplyModifiedPropertiesWithoutUndo();

            Health health = rama.AddComponent<Health>();
            SerializedObject healthSo = new SerializedObject(health);
            healthSo.FindProperty("_maximumHealth").floatValue = 100f;
            healthSo.FindProperty("_defeatBehaviour").enumValueIndex = (int)DefeatBehaviour.None;
            healthSo.ApplyModifiedPropertiesWithoutUndo();

            RamaAnimationDriver animDriver = rama.AddComponent<RamaAnimationDriver>();
            SerializedObject animSo = new SerializedObject(animDriver);
            animSo.FindProperty("_animatorComponent").objectReferenceValue = animator;
            animSo.FindProperty("_playerControllerComponent").objectReferenceValue = playerController;
            animSo.FindProperty("_playerCombatComponent").objectReferenceValue = playerCombat;
            animSo.FindProperty("_healthComponent").objectReferenceValue = health;
            animSo.FindProperty("_bowRootTransform").objectReferenceValue = bowRoot;
            animSo.FindProperty("_bowStringMidTransform").objectReferenceValue = bowStringMid;
            animSo.FindProperty("_spineAimTransform").objectReferenceValue = boneByName["Chest"];
            animSo.FindProperty("_nockedArrowVisual").objectReferenceValue = nockedArrow;
            animSo.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = PrefabsFolder + "/Rama_Character.prefab";
            PrefabUtility.SaveAsPrefabAsset(rama, prefabPath);
            UnityEngine.Object.DestroyImmediate(rama);
        }
    }
}
