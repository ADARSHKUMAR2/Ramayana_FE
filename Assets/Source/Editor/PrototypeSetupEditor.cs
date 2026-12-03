using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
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
        private const string MobileCanvasName = "MobileControlsCanvas";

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

            CreateMobileControls();

            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[Project Ayodhya] M2 TestArena setup complete.");
        }

        private static void CreateMobileControls()
        {
            GameObject existingCanvas = GameObject.Find(MobileCanvasName);
            if (existingCanvas != null)
            {
                Object.DestroyImmediate(existingCanvas);
            }

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject eventSystemObject = new GameObject("EventSystem");
                eventSystemObject.AddComponent<EventSystem>();
                UnityEngine.InputSystem.UI.InputSystemUIInputModule inputModule =
                    eventSystemObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                inputModule.AssignDefaultActions();
            }

            GameObject canvasObject = new GameObject(MobileCanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            MobileInputController mobileInputController = canvasObject.AddComponent<MobileInputController>();
            ConfigureTouchVisibility(canvasObject);

            RectTransform lookArea = CreateRect("LookArea", canvasObject.transform,
                new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), new Vector2(1f, 1f));
            lookArea.SetAsFirstSibling();
            Image lookImage = lookArea.gameObject.AddComponent<Image>();
            lookImage.color = new Color(1f, 1f, 1f, 0.015f);
            lookImage.raycastTarget = true;
            AddPointerHandler(lookArea.gameObject, "HandleLookPointerDown", "HandleLookPointerUp", "HandleLookDrag", mobileInputController);

            RectTransform movementArea = CreateRect("MovementArea", canvasObject.transform,
                new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(235f, 190f));
            movementArea.sizeDelta = new Vector2(340f, 340f);
            Image movementAreaImage = movementArea.gameObject.AddComponent<Image>();
            movementAreaImage.color = new Color(0.08f, 0.1f, 0.13f, 0.28f);
            movementAreaImage.raycastTarget = true;
            AddPointerHandler(movementArea.gameObject, "HandleMovePointerDown", "HandleMovePointerUp", "HandleMoveDrag", mobileInputController);

            RectTransform stick = CreateRect("Stick", movementArea,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            stick.sizeDelta = new Vector2(90f, 90f);
            Image stickImage = stick.gameObject.AddComponent<Image>();
            stickImage.color = new Color(0.85f, 0.9f, 1f, 0.42f);
            stickImage.raycastTarget = false;
            mobileInputController.Configure(movementArea, stick);

            CreateActionButton(canvasObject.transform, "JumpButton", "JUMP", mobileInputController,
                nameof(MobileInputController.OnJumpButtonPressed), Vector2.one, new Vector2(1f, 0f), new Vector2(-150f, 155f));

            RectTransform sprintButton = CreateActionButton(canvasObject.transform, "SprintButton", "RUN", mobileInputController,
                nameof(MobileInputController.OnSprintButtonPressed), Vector2.one, new Vector2(1f, 0f), new Vector2(-275f, 155f));
            AddPointerHandler(sprintButton.gameObject, nameof(MobileInputController.HandleSprintPointerDown), nameof(MobileInputController.HandleSprintPointerUp), null, mobileInputController);

            RectTransform aimButton = CreateActionButton(canvasObject.transform, "AimButton", "AIM", mobileInputController,
                nameof(MobileInputController.OnAimButtonPressed), Vector2.one, new Vector2(1f, 0f), new Vector2(-150f, 285f));
            aimButton.GetComponent<Button>().enabled = false;
            AddPointerHandler(aimButton.gameObject, nameof(MobileInputController.HandleAimPointerDown), nameof(MobileInputController.HandleAimPointerUp), null, mobileInputController);

            sprintButton.GetComponent<Button>().enabled = false;

            CreateActionButton(canvasObject.transform, "FireButton", "FIRE", mobileInputController,
                nameof(MobileInputController.OnFireButtonPressed), Vector2.one, new Vector2(1f, 0f), new Vector2(-285f, 315f));

            EditorUtility.SetDirty(canvasObject);
        }

        private static void ConfigureTouchVisibility(GameObject canvasObject)
        {
            canvasObject.GetComponent<MobileInputController>().ConfigureTouchVisibility(true);
        }

        private static RectTransform CreateActionButton(
            Transform parent,
            string objectName,
            string label,
            MobileInputController mobileInputController,
            string clickMethod,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition)
        {
            RectTransform buttonRect = CreateRect(objectName, parent, anchorMin, anchorMax, anchorMax, anchorMax);
            buttonRect.sizeDelta = new Vector2(104f, 104f);
            buttonRect.anchoredPosition = anchoredPosition;

            Image buttonImage = buttonRect.gameObject.AddComponent<Image>();
            buttonImage.color = new Color(0.08f, 0.1f, 0.13f, 0.64f);
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            button.onClick.AddListener(() =>
            {
                switch (clickMethod)
                {
                    case nameof(MobileInputController.OnJumpButtonPressed):
                        mobileInputController.OnJumpButtonPressed();
                        break;
                    case nameof(MobileInputController.OnFireButtonPressed):
                        mobileInputController.OnFireButtonPressed();
                        break;
                }
            });

            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(buttonRect, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            Text text = labelObject.GetComponent<Text>();
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 22;
            text.raycastTarget = false;

            return buttonRect;
        }

        private static RectTransform CreateRect(
            string objectName,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition)
        {
            GameObject rectObject = new GameObject(objectName, typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            RectTransform rectTransform = rectObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.pivot = pivot;
            rectTransform.anchoredPosition = anchoredPosition;
            if (anchorMin != anchorMax)
            {
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;
            }

            return rectTransform;
        }

        private static void AddPointerHandler(
            GameObject target,
            string pointerDownMethod,
            string pointerUpMethod,
            string dragMethod,
            MobileInputController mobileInputController)
        {
            MobilePointerHandler pointerHandler = target.AddComponent<MobilePointerHandler>();
            pointerHandler.Configure(mobileInputController, pointerDownMethod, pointerUpMethod, dragMethod);
        }
    }
}
