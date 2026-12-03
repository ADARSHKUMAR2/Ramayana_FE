using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Source.Combat;
using Source.Player;

namespace Source.Editor
{
    public static class PrototypeSetupEditor
    {
        private const string ArrowPrefabPath = "Assets/Prefabs/Player/Arrow_Placeholder.prefab";
        private const string RamaPrefabPath = "Assets/Prefabs/Player/Rama_Placeholder.prefab";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string TestArenaScenePath = "Assets/Scenes/TestArena.unity";

        [MenuItem("Project Ayodhya/Setup M2 TestArena")]
        public static void SetupM2TestArena()
        {
            InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);

            Projectile arrowPrefab = CreateArrowPrefab();
            GameObject ramaPrefab = CreateRamaPrefab(arrowPrefab, inputActions);

            SetupTestArenaScene(ramaPrefab, inputActions);
        }

        private static Projectile CreateArrowPrefab()
        {
            GameObject arrowRoot = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            arrowRoot.name = "Arrow_Placeholder";
            arrowRoot.transform.localScale = new Vector3(0.08f, 0.35f, 0.08f);

            CapsuleCollider collider = arrowRoot.GetComponent<CapsuleCollider>();
            collider.isTrigger = true;

            Rigidbody rigidbody = arrowRoot.AddComponent<Rigidbody>();
            rigidbody.useGravity = false;
            rigidbody.isKinematic = true;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            Projectile projectile = arrowRoot.AddComponent<Projectile>();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(arrowRoot, ArrowPrefabPath);
            Object.DestroyImmediate(arrowRoot);

            return savedPrefab.GetComponent<Projectile>();
        }

        private static GameObject CreateRamaPrefab(Projectile arrowPrefab, InputActionAsset inputActions)
        {
            GameObject rama = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rama.name = "Rama_Placeholder";
            rama.tag = "Player";

            Object.DestroyImmediate(rama.GetComponent<CapsuleCollider>());
            CharacterController controller = rama.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 1f, 0f);
            controller.height = 2f;

            // Offset visual mesh so feet sit at y = 0
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<CapsuleCollider>());
            visual.transform.SetParent(rama.transform);
            visual.transform.localPosition = new Vector3(0f, 1f, 0f);

            // Remove MeshFilter/MeshRenderer from root since Visual holds it
            Object.DestroyImmediate(rama.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(rama.GetComponent<MeshFilter>());

            GameObject spawnPoint = new GameObject("ArrowSpawnPoint");
            spawnPoint.transform.SetParent(rama.transform);
            spawnPoint.transform.localPosition = new Vector3(0.35f, 1.4f, 0.6f);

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
            combatSo.FindProperty("_arrowSpawnPoint").objectReferenceValue = spawnPoint.transform;
            combatSo.FindProperty("_inputActions").objectReferenceValue = inputActions;
            combatSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(rama, RamaPrefabPath);
            Object.DestroyImmediate(rama);

            return savedPrefab;
        }

        private static void SetupTestArenaScene(GameObject ramaPrefab, InputActionAsset inputActions)
        {
            EditorSceneManager.OpenScene(TestArenaScenePath, OpenSceneMode.Single);

            if (GameObject.Find("Ground") == null)
            {
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Ground";
                ground.transform.localScale = new Vector3(5f, 1f, 5f);
            }

            GameObject ramaInstance = GameObject.FindWithTag("Player");
            if (ramaInstance == null)
            {
                ramaInstance = (GameObject)PrefabUtility.InstantiatePrefab(ramaPrefab);
                ramaInstance.transform.position = Vector3.zero;
            }

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            CameraController camController = mainCam.GetComponent<CameraController>();
            if (camController == null)
            {
                camController = mainCam.gameObject.AddComponent<CameraController>();
            }

            SerializedObject camSo = new SerializedObject(camController);
            camSo.FindProperty("_target").objectReferenceValue = ramaInstance.transform;
            camSo.FindProperty("_inputActions").objectReferenceValue = inputActions;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject dummy = GameObject.Find("TargetDummy");
            if (dummy == null)
            {
                dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                dummy.name = "TargetDummy";
                dummy.transform.position = new Vector3(0f, 1f, 10f);
            }

            Health healthComponent = dummy.GetComponent<Health>();
            if (healthComponent == null)
            {
                healthComponent = dummy.AddComponent<Health>();
            }

            SerializedObject healthSo = new SerializedObject(healthComponent);
            healthSo.FindProperty("_maximumHealth").floatValue = 100f;
            healthSo.FindProperty("_defeatBehaviour").enumValueIndex = (int)DefeatBehaviour.DeactivateGameObject;
            healthSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[Project Ayodhya] M2 TestArena setup complete.");
        }
    }
}
