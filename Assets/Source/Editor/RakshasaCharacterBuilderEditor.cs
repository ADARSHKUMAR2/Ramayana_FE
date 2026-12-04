using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Source.Enemies;

namespace Source.Editor
{
    public static class RakshasaCharacterBuilderEditor
    {
        private const string CharacterRoot = "Assets/Art/Characters/Enemies/Rakshasa";
        private const string MaterialFolder = CharacterRoot + "/Materials";
        private const string AnimationFolder = CharacterRoot + "/Animations";
        private const string PrefabFolder = "Assets/Prefabs/Enemies";
        private const string PrefabPath = PrefabFolder + "/Rakshasa_Enemy.prefab";
        private const string ControllerPath = AnimationFolder + "/Rakshasa_AnimatorController.controller";

        private static readonly Color AshSkinColor = new Color(0.20f, 0.22f, 0.24f, 1f);
        private static readonly Color ArmorGoldColor = new Color(0.70f, 0.43f, 0.12f, 1f);
        private static readonly Color ClothRedColor = new Color(0.48f, 0.055f, 0.045f, 1f);
        private static readonly Color HairColor = new Color(0.035f, 0.025f, 0.025f, 1f);
        private static readonly Color EyeColor = new Color(0.85f, 0.10f, 0.035f, 1f);

        [MenuItem("Project Ayodhya/Build Rakshasa Enemy Character")]
        public static void BuildRakshasaEnemyCharacter()
        {
            EnsureFolder("Assets/Art/Characters", "Enemies");
            EnsureFolder("Assets/Art/Characters/Enemies", "Rakshasa");
            EnsureFolder(CharacterRoot, "Materials");
            EnsureFolder(CharacterRoot, "Animations");
            EnsureFolder("Assets/Prefabs", "Enemies");

            Material skin = GetOrCreateMaterial("Rakshasa_AshSkin", AshSkinColor, 0.15f, 0f);
            Material armor = GetOrCreateMaterial("Rakshasa_AntiqueGold", ArmorGoldColor, 0.48f, 0f);
            Material cloth = GetOrCreateMaterial("Rakshasa_SaffronRedCloth", ClothRedColor, 0.08f, 0f);
            Material hair = GetOrCreateMaterial("Rakshasa_BlackHair", HairColor, 0.08f, 0f);
            Material eyes = GetOrCreateMaterial("Rakshasa_Eyes", EyeColor, 0.2f, 0f);

            AnimatorController animatorController = BuildAnimatorController();
            GameObject root = BuildEnemyHierarchy(skin, armor, cloth, hair, eyes, animatorController);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log("Built Rakshasa enemy prefab, Animator Controller, and Idle/Walk/Victory/Death clips at " + PrefabPath);
        }

        private static GameObject BuildEnemyHierarchy(Material skin, Material armor, Material cloth, Material hair, Material eyes, AnimatorController controller)
        {
            GameObject root = new GameObject("Rakshasa_Enemy");
            CharacterController characterController = root.AddComponent<CharacterController>();
            characterController.center = new Vector3(0f, 1.25f, 0f);
            characterController.height = 2.5f;
            characterController.radius = 0.48f;

            Transform hips = CreateBone("Hips", root.transform, new Vector3(0f, 1.05f, 0f));
            Transform spine = CreateBone("Spine", hips, new Vector3(0f, 0.32f, 0f));
            Transform chest = CreateBone("Chest", spine, new Vector3(0f, 0.35f, 0f));
            Transform neck = CreateBone("Neck", chest, new Vector3(0f, 0.48f, 0f));
            Transform head = CreateBone("Head", neck, new Vector3(0f, 0.18f, 0f));
            Transform leftUpperArm = CreateBone("LeftUpperArm", chest, new Vector3(-0.48f, 0.22f, 0f));
            Transform leftLowerArm = CreateBone("LeftLowerArm", leftUpperArm, new Vector3(-0.48f, -0.05f, 0f));
            Transform rightUpperArm = CreateBone("RightUpperArm", chest, new Vector3(0.48f, 0.22f, 0f));
            Transform rightLowerArm = CreateBone("RightLowerArm", rightUpperArm, new Vector3(0.48f, -0.05f, 0f));
            Transform leftUpperLeg = CreateBone("LeftUpperLeg", hips, new Vector3(-0.23f, -0.22f, 0f));
            Transform leftLowerLeg = CreateBone("LeftLowerLeg", leftUpperLeg, new Vector3(0f, -0.58f, 0f));
            Transform rightUpperLeg = CreateBone("RightUpperLeg", hips, new Vector3(0.23f, -0.22f, 0f));
            Transform rightLowerLeg = CreateBone("RightLowerLeg", rightUpperLeg, new Vector3(0f, -0.58f, 0f));

            CreatePrimitivePart("Dhoti", PrimitiveType.Capsule, hips, new Vector3(0f, -0.05f, 0f), new Vector3(0.78f, 0.68f, 0.52f), cloth, Vector3.zero);
            CreatePrimitivePart("Torso", PrimitiveType.Capsule, spine, new Vector3(0f, 0.35f, 0f), new Vector3(1.0f, 0.83f, 0.56f), skin, Vector3.zero);
            CreatePrimitivePart("ChestArmor", PrimitiveType.Sphere, chest, new Vector3(0f, 0.27f, 0.02f), new Vector3(1.08f, 0.54f, 0.61f), armor, Vector3.zero);
            CreatePrimitivePart("ArmorMedallion", PrimitiveType.Sphere, chest, new Vector3(0f, 0.15f, -0.31f), new Vector3(0.28f, 0.32f, 0.12f), armor, Vector3.zero);
            CreatePrimitivePart("Head", PrimitiveType.Sphere, head, new Vector3(0f, 0.06f, 0f), new Vector3(0.60f, 0.66f, 0.55f), skin, Vector3.zero);
            CreatePrimitivePart("JawBeard", PrimitiveType.Sphere, head, new Vector3(0f, -0.30f, -0.12f), new Vector3(0.62f, 0.38f, 0.54f), hair, Vector3.zero);
            CreatePrimitivePart("MustacheLeft", PrimitiveType.Sphere, head, new Vector3(-0.28f, -0.02f, -0.31f), new Vector3(0.34f, 0.14f, 0.16f), hair, new Vector3(0f, 0f, -18f));
            CreatePrimitivePart("MustacheRight", PrimitiveType.Sphere, head, new Vector3(0.28f, -0.02f, -0.31f), new Vector3(0.34f, 0.14f, 0.16f), hair, new Vector3(0f, 0f, 18f));
            CreatePrimitivePart("Topknot", PrimitiveType.Sphere, head, new Vector3(0f, 0.50f, 0f), new Vector3(0.25f, 0.48f, 0.25f), hair, Vector3.zero);
            CreatePrimitivePart("CrownBase", PrimitiveType.Cylinder, head, new Vector3(0f, 0.38f, 0f), new Vector3(0.40f, 0.10f, 0.40f), armor, Vector3.zero);
            CreatePrimitivePart("LeftHorn", PrimitiveType.Capsule, head, new Vector3(-0.35f, 0.34f, 0f), new Vector3(0.18f, 0.50f, 0.18f), armor, new Vector3(0f, 0f, -24f));
            CreatePrimitivePart("RightHorn", PrimitiveType.Capsule, head, new Vector3(0.35f, 0.34f, 0f), new Vector3(0.18f, 0.50f, 0.18f), armor, new Vector3(0f, 0f, 24f));
            CreatePrimitivePart("LeftEye", PrimitiveType.Sphere, head, new Vector3(-0.16f, 0.12f, -0.28f), new Vector3(0.11f, 0.07f, 0.045f), eyes, Vector3.zero);
            CreatePrimitivePart("RightEye", PrimitiveType.Sphere, head, new Vector3(0.16f, 0.12f, -0.28f), new Vector3(0.11f, 0.07f, 0.045f), eyes, Vector3.zero);
            CreatePrimitivePart("Belt", PrimitiveType.Cylinder, hips, new Vector3(0f, 0.24f, 0f), new Vector3(0.48f, 0.10f, 0.48f), armor, Vector3.zero);
            CreatePrimitivePart("BeltPlate", PrimitiveType.Cube, hips, new Vector3(0f, 0.22f, -0.42f), new Vector3(0.38f, 0.42f, 0.10f), armor, Vector3.zero);

            CreateBoneLimb("LeftArm", leftUpperArm, leftLowerArm, skin, armor, -1f);
            CreateBoneLimb("RightArm", rightUpperArm, rightLowerArm, skin, armor, 1f);
            CreateBoneLimb("LeftLeg", leftUpperLeg, leftLowerLeg, skin, armor, -1f);
            CreateBoneLimb("RightLeg", rightUpperLeg, rightLowerLeg, skin, armor, 1f);

            Transform weaponRoot = new GameObject("Trident").transform;
            weaponRoot.SetParent(rightLowerArm, false);
            weaponRoot.localPosition = new Vector3(0.10f, -0.38f, 0.05f);
            CreatePrimitivePart("TridentShaft", PrimitiveType.Cylinder, weaponRoot, new Vector3(0f, -0.20f, 0f), new Vector3(0.055f, 1.05f, 0.055f), hair, new Vector3(0f, 0f, 90f));
            CreatePrimitivePart("TridentHead", PrimitiveType.Capsule, weaponRoot, new Vector3(0f, 0.95f, 0f), new Vector3(0.20f, 0.42f, 0.20f), armor, Vector3.zero);
            CreatePrimitivePart("TridentLeftProng", PrimitiveType.Capsule, weaponRoot, new Vector3(-0.15f, 0.78f, 0f), new Vector3(0.10f, 0.28f, 0.10f), armor, new Vector3(0f, 0f, -30f));
            CreatePrimitivePart("TridentRightProng", PrimitiveType.Capsule, weaponRoot, new Vector3(0.15f, 0.78f, 0f), new Vector3(0.10f, 0.28f, 0.10f), armor, new Vector3(0f, 0f, 30f));

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            root.AddComponent<EnemyAnimationDriver>();

            return root;
        }

        private static void CreateBoneLimb(string limbName, Transform upperBone, Transform lowerBone, Material skin, Material armor, float side)
        {
            CreatePrimitivePart(limbName + "Upper", PrimitiveType.Capsule, upperBone, new Vector3(0f, -0.25f, 0f), new Vector3(0.43f, 0.48f, 0.43f), skin, new Vector3(0f, 0f, side * -90f));
            CreatePrimitivePart(limbName + "Lower", PrimitiveType.Capsule, lowerBone, new Vector3(0f, -0.28f, 0f), new Vector3(0.34f, 0.42f, 0.34f), skin, new Vector3(0f, 0f, side * -90f));
            CreatePrimitivePart(limbName + "Bracer", PrimitiveType.Cylinder, lowerBone, new Vector3(0f, -0.12f, 0f), new Vector3(0.39f, 0.13f, 0.39f), armor, new Vector3(0f, 0f, side * -90f));
        }

        private static Transform CreateBone(string boneName, Transform parent, Vector3 localPosition)
        {
            GameObject boneObject = new GameObject(boneName);
            boneObject.transform.SetParent(parent, false);
            boneObject.transform.localPosition = localPosition;
            return boneObject.transform;
        }

        private static void CreatePrimitivePart(string partName, PrimitiveType primitiveType, Transform parent,
            Vector3 localPosition, Vector3 localScale, Material material, Vector3 localEulerAngles)
        {
            GameObject part = GameObject.CreatePrimitive(primitiveType);
            part.name = partName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = Quaternion.Euler(localEulerAngles);
            part.transform.localScale = localScale;

            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;

            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
        }

        private static AnimatorController BuildAnimatorController()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Victory", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimationClip idleClip = CreateAnimationClip("Rakshasa_Idle", false, false);
            AnimationClip walkClip = CreateAnimationClip("Rakshasa_Walk", true, true);
            AnimationClip victoryClip = CreateAnimationClip("Rakshasa_Victory", false, false);
            AnimationClip deathClip = CreateAnimationClip("Rakshasa_Death", false, false);

            AnimatorState idleState = controller.CreateBlendTreeInController("Locomotion", out BlendTree locomotionTree, 0);
            locomotionTree.blendType = BlendTreeType.Simple1D;
            locomotionTree.blendParameter = "MoveSpeed";
            locomotionTree.useAutomaticThresholds = false;
            locomotionTree.AddChild(idleClip, 0f);
            locomotionTree.AddChild(walkClip, 1f);
            stateMachine.defaultState = idleState;

            AnimatorState victoryState = stateMachine.AddState("Victory");
            victoryState.motion = victoryClip;
            AnimatorState deathState = stateMachine.AddState("Death");
            deathState.motion = deathClip;

            AnimatorStateTransition toVictory = idleState.AddTransition(victoryState);
            toVictory.AddCondition(AnimatorConditionMode.If, 0f, "Victory");
            toVictory.hasExitTime = false;
            toVictory.duration = 0.18f;

            AnimatorStateTransition toDeathFromLocomotion = idleState.AddTransition(deathState);
            toDeathFromLocomotion.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            toDeathFromLocomotion.hasExitTime = false;
            toDeathFromLocomotion.duration = 0.12f;

            AnimatorStateTransition toDeathFromVictory = victoryState.AddTransition(deathState);
            toDeathFromVictory.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            toDeathFromVictory.hasExitTime = false;
            toDeathFromVictory.duration = 0.12f;

            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimationClip CreateAnimationClip(string clipName, bool loop, bool walking)
        {
            string clipPath = AnimationFolder + "/" + clipName + ".anim";
            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (existing != null) AssetDatabase.DeleteAsset(clipPath);

            AnimationClip clip = new AnimationClip { name = clipName, frameRate = 30f };
            SetRotationCurve(clip, "Hips", Vector3.zero, walking ? new Vector3(0f, 0f, 4f) : new Vector3(0f, 0f, -3f), 0.8f, loop);

            if (walking)
            {
                SetRotationCurve(clip, "Hips/LeftUpperLeg", new Vector3(0f, 0f, -28f), new Vector3(0f, 0f, 28f), 0.8f, true);
                SetRotationCurve(clip, "Hips/RightUpperLeg", new Vector3(0f, 0f, 28f), new Vector3(0f, 0f, -28f), 0.8f, true);
                SetRotationCurve(clip, "Hips/Spine/Chest/LeftUpperArm", new Vector3(0f, 0f, 18f), new Vector3(0f, 0f, -18f), 0.8f, true);
                SetRotationCurve(clip, "Hips/Spine/Chest/RightUpperArm", new Vector3(0f, 0f, -18f), new Vector3(0f, 0f, 18f), 0.8f, true);
            }
            else if (clipName == "Rakshasa_Victory")
            {
                SetRotationCurve(clip, "Hips/Spine/Chest/LeftUpperArm", Vector3.zero, new Vector3(0f, 0f, -88f), 1.2f, false);
                SetRotationCurve(clip, "Hips/Spine/Chest/RightUpperArm", Vector3.zero, new Vector3(0f, 0f, 88f), 1.2f, false);
                SetRotationCurve(clip, "Hips/Spine/Chest", Vector3.zero, new Vector3(-7f, 0f, 0f), 1.2f, false);
            }
            else if (clipName == "Rakshasa_Death")
            {
                SetRotationCurve(clip, "Hips", Vector3.zero, new Vector3(72f, 0f, 0f), 1.5f, false);
                SetRotationCurve(clip, "Hips/Spine/Chest", Vector3.zero, new Vector3(-55f, 0f, 0f), 1.5f, false);
                SetRotationCurve(clip, "Hips/Spine/Chest/LeftUpperArm", Vector3.zero, new Vector3(0f, 0f, -46f), 1.5f, false);
                SetRotationCurve(clip, "Hips/Spine/Chest/RightUpperArm", Vector3.zero, new Vector3(0f, 0f, 46f), 1.5f, false);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        private static void SetRotationCurve(AnimationClip clip, string bonePath, Vector3 startEuler, Vector3 endEuler, float duration, bool loop)
        {
            Quaternion startRotation = Quaternion.Euler(startEuler);
            Quaternion middleRotation = Quaternion.Euler(endEuler);
            Quaternion endRotation = loop ? startRotation : middleRotation;
            float middleTime = duration * 0.5f;

            AnimationCurve xCurve = new AnimationCurve(
                new Keyframe(0f, startRotation.x),
                new Keyframe(middleTime, middleRotation.x),
                new Keyframe(duration, endRotation.x));
            AnimationCurve yCurve = new AnimationCurve(
                new Keyframe(0f, startRotation.y),
                new Keyframe(middleTime, middleRotation.y),
                new Keyframe(duration, endRotation.y));
            AnimationCurve zCurve = new AnimationCurve(
                new Keyframe(0f, startRotation.z),
                new Keyframe(middleTime, middleRotation.z),
                new Keyframe(duration, endRotation.z));
            AnimationCurve wCurve = new AnimationCurve(
                new Keyframe(0f, startRotation.w),
                new Keyframe(middleTime, middleRotation.w),
                new Keyframe(duration, endRotation.w));

            clip.SetCurve(bonePath, typeof(Transform), "localRotation.x", xCurve);
            clip.SetCurve(bonePath, typeof(Transform), "localRotation.y", yCurve);
            clip.SetCurve(bonePath, typeof(Transform), "localRotation.z", zCurve);
            clip.SetCurve(bonePath, typeof(Transform), "localRotation.w", wCurve);
        }

        private static Material GetOrCreateMaterial(string materialName, Color color, float metallic, float smoothness)
        {
            string materialPath = MaterialFolder + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                material = new Material(shader) { name = materialName };
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string folderPath = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(folderPath)) AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}