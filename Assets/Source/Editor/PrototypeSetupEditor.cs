using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Source.Combat;
using Source.Interaction;
using Source.Player;

namespace Source.Editor
{
    public static class PrototypeSetupEditor
    {
        private const string ArrowPrefabPath = "Assets/Prefabs/Player/Arrow_Placeholder.prefab";
        private const string RamaPrefabPath = "Assets/Prefabs/Player/Rama_Placeholder.prefab";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string TestArenaScenePath = "Assets/Scenes/TestArena.unity";
        private const string ForestSliceScenePath = "Assets/Scenes/ForestSlice.unity";
        private const string MobileCanvasName = "MobileControlsCanvas";

        [MenuItem("Project Ayodhya/Setup M2 TestArena")]
        public static void SetupM2TestArena()
        {
            InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);

            Projectile arrowPrefab = CreateArrowPrefab();
            GameObject ramaPrefab = CreateRamaPrefab(arrowPrefab, inputActions);

            SetupTestArenaScene(ramaPrefab, inputActions);
        }

        [MenuItem("Project Ayodhya/Create Forest Slice Blockout")]
        public static void CreateForestSliceBlockout()
        {
            SceneAsset existingScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ForestSliceScenePath);
            if (existingScene != null)
            {
                bool confirmed = EditorUtility.DisplayDialog(
                    "Rebuild Forest Slice?",
                    "This will replace the contents of ForestSlice.unity with the generated blockout.",
                    "Rebuild",
                    "Cancel");
                if (!confirmed) return;
            }

            Scene forestScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildForestSliceScene();
            EditorSceneManager.SaveScene(forestScene, ForestSliceScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Project Ayodhya] Forest Slice blockout created at " + ForestSliceScenePath);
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

            InteractionController interactionController = rama.AddComponent<InteractionController>();
            SerializedObject interactionSo = new SerializedObject(interactionController);
            interactionSo.FindProperty("_inputActions").objectReferenceValue = inputActions;
            interactionSo.ApplyModifiedPropertiesWithoutUndo();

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

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystemObject = new GameObject("EventSystem");
                eventSystemObject.AddComponent<EventSystem>();
                UnityEngine.InputSystem.UI.InputSystemUIInputModule inputModule =
                    eventSystemObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                inputModule.AssignDefaultActions();
            }

            GameObject canvasObject = new GameObject(MobileCanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetAsFirstSibling();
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

            CreateActionButton(canvasObject.transform, "InteractButton", "USE", mobileInputController,
                nameof(MobileInputController.OnInteractButtonPressed), Vector2.one, new Vector2(1f, 0f), new Vector2(-150f, 430f));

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

        private static void BuildForestSliceScene()
        {
            Material trailMaterial = CreateSceneMaterial("TrailEarth", new Color(0.38f, 0.29f, 0.18f));
            Material leafDark = CreateSceneMaterial("CanopyDark", new Color(0.09f, 0.22f, 0.13f));
            Material leafMid = CreateSceneMaterial("CanopyGreen", new Color(0.16f, 0.34f, 0.18f));
            Material leafLight = CreateSceneMaterial("CanopySunlit", new Color(0.35f, 0.48f, 0.20f));
            Material bark = CreateSceneMaterial("TreeBark", new Color(0.26f, 0.19f, 0.12f));
            Material groundMaterial = CreateSceneMaterial("ForestGround", new Color(0.22f, 0.29f, 0.18f));
            Material rock = CreateSceneMaterial("WarmStone", new Color(0.48f, 0.43f, 0.34f));
            Material water = CreateSceneMaterial("Water", new Color(0.12f, 0.43f, 0.57f, 0.82f));
            Material ruinStone = CreateSceneMaterial("AncientStone", new Color(0.57f, 0.48f, 0.34f));
            Material goldStone = CreateSceneMaterial("CarvedStoneAccent", new Color(0.73f, 0.59f, 0.31f));

            CreateDirectionalLight();
            CreateEnvironmentLighting();

            Transform root = CreateGroup("ForestOfTrials", Vector3.zero);
            Transform terrainGroup = CreateGroup("TerrainAndTrail", root);
            Transform forestGroup = CreateGroup("ForestCanopy", root);
            Transform riverGroup = CreateGroup("RiverAndWaterfall", root);
            Transform landmarkGroup = CreateGroup("AncientLandmark", root);
            Transform propsGroup = CreateGroup("ForestDetails", root);

            CreatePrimitive("ForestGround", PrimitiveType.Cube, new Vector3(0f, -1.2f, 22f), new Vector3(52f, 2f, 72f), groundMaterial, terrainGroup);
            CreateWindingTrail(trailMaterial, terrainGroup);
            CreateHillRidges(rock, leafDark, leafMid, terrainGroup);
            CreateForestTrees(bark, leafDark, leafMid, leafLight, forestGroup);
            CreateWaterfallAndPool(water, rock, riverGroup);
            CreateAncientLandmark(ruinStone, goldStone, landmarkGroup);
            CreateForestDetails(rock, bark, leafLight, propsGroup);
            CreateForestLightingAndFog();
            PlaceForestPlayer();
            CreateForestSignpost(ruinStone, goldStone, propsGroup);
            CreateMobileControls();
        }

        private static Material CreateSceneMaterial(string materialName, Color color)
        {
            const string materialFolderPath = "Assets/Art/Materials/ForestSlice";
            if (!AssetDatabase.IsValidFolder(materialFolderPath))
            {
                AssetDatabase.CreateFolder("Assets/Art/Materials", "ForestSlice");
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            string assetPath = materialFolderPath + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(shader) { name = materialName };
                AssetDatabase.CreateAsset(material, assetPath);
            }

            material.shader = shader;
            material.color = color;

            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.12f);
            if (materialName == "Water")
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            return material;
        }

        private static Transform CreateGroup(string groupName, Vector3 position)
        {
            GameObject groupObject = new GameObject(groupName);
            groupObject.transform.position = position;
            return groupObject.transform;
        }

        private static Transform CreateGroup(string groupName, Transform parent)
        {
            Transform group = CreateGroup(groupName, Vector3.zero);
            group.SetParent(parent, false);
            return group;
        }

        private static GameObject CreatePrimitive(
            string objectName,
            PrimitiveType primitiveType,
            Vector3 position,
            Vector3 scale,
            Material material,
            Transform parent,
            Vector3 rotation = default)
        {
            GameObject instance = GameObject.CreatePrimitive(primitiveType);
            instance.name = objectName;
            instance.transform.SetParent(parent, true);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(rotation));
            instance.transform.localScale = scale;

            Renderer renderer = instance.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
            return instance;
        }

        private static void CreateWindingTrail(Material trailMaterial, Transform parent)
        {
            Vector3[] points =
            {
                new Vector3(0f, -0.12f, -8f),
                new Vector3(2f, -0.11f, 1f),
                new Vector3(-3f, -0.10f, 11f),
                new Vector3(-1f, -0.09f, 21f),
                new Vector3(5f, -0.08f, 31f),
                new Vector3(8f, -0.07f, 41f)
            };

            for (int index = 0; index < points.Length - 1; index++)
            {
                Vector3 start = points[index];
                Vector3 end = points[index + 1];
                Vector3 delta = end - start;
                Vector3 midpoint = (start + end) * 0.5f;
                GameObject trailSegment = CreatePrimitive(
                    "TrailSegment_" + (index + 1),
                    PrimitiveType.Cube,
                    midpoint,
                    new Vector3(5.5f, 0.16f, delta.magnitude + 1.5f),
                    trailMaterial,
                    parent);
                trailSegment.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            }
        }

        private static void CreateHillRidges(Material rock, Material darkGreen, Material midGreen, Transform parent)
        {
            CreatePrimitive("LeftRidgeRock", PrimitiveType.Sphere, new Vector3(-22f, 5f, 24f), new Vector3(18f, 17f, 62f), rock, parent, new Vector3(0f, 0f, 5f));
            CreatePrimitive("RightRidgeRock", PrimitiveType.Sphere, new Vector3(23f, 7f, 30f), new Vector3(16f, 22f, 66f), rock, parent, new Vector3(0f, 0f, -7f));
            CreatePrimitive("BackHill_01", PrimitiveType.Sphere, new Vector3(-17f, 14f, 64f), new Vector3(30f, 28f, 29f), midGreen, parent);
            CreatePrimitive("BackHill_02", PrimitiveType.Sphere, new Vector3(10f, 19f, 72f), new Vector3(36f, 34f, 34f), darkGreen, parent);
            CreatePrimitive("BackHill_03", PrimitiveType.Sphere, new Vector3(35f, 13f, 63f), new Vector3(30f, 26f, 30f), midGreen, parent);
        }

        private static void CreateForestTrees(Material bark, Material darkLeaf, Material midLeaf, Material lightLeaf, Transform parent)
        {
            System.Random random = new System.Random(2405);
            for (int index = 0; index < 54; index++)
            {
                float z = -7f + (float)random.NextDouble() * 70f;
                float side = random.Next(0, 2) == 0 ? -1f : 1f;
                float x = side * (8.5f + (float)random.NextDouble() * 13f);
                float trunkHeight = 4.5f + (float)random.NextDouble() * 4f;
                float canopyWidth = 3.3f + (float)random.NextDouble() * 3.5f;
                float canopyHeight = 2.6f + (float)random.NextDouble() * 3f;
                Vector3 trunkPosition = new Vector3(x, trunkHeight * 0.5f - 0.05f, z);

                GameObject trunk = CreatePrimitive("TreeTrunk_" + index, PrimitiveType.Cylinder, trunkPosition,
                    new Vector3(0.42f + (float)random.NextDouble() * 0.35f, trunkHeight * 0.5f, 0.42f + (float)random.NextDouble() * 0.35f), bark, parent);
                trunk.GetComponent<Collider>().enabled = false;

                Material canopyMaterial = index % 7 == 0 ? lightLeaf : index % 2 == 0 ? midLeaf : darkLeaf;
                Vector3 canopyPosition = new Vector3(x, trunkHeight + canopyHeight * 0.38f, z);
                GameObject canopy = CreatePrimitive("Canopy_" + index, PrimitiveType.Sphere, canopyPosition,
                    new Vector3(canopyWidth, canopyHeight, canopyWidth), canopyMaterial, parent,
                    new Vector3(0f, (float)random.NextDouble() * 360f, (float)(random.NextDouble() * 12f - 6f)));
                canopy.GetComponent<Collider>().enabled = false;

                if (index % 3 == 0)
                {
                    GameObject canopyCluster = CreatePrimitive("CanopyCluster_" + index, PrimitiveType.Sphere,
                        canopyPosition + new Vector3(side * canopyWidth * 0.48f, 0.4f, -0.5f),
                        new Vector3(canopyWidth * 0.64f, canopyHeight * 0.72f, canopyWidth * 0.68f),
                        index % 2 == 0 ? darkLeaf : midLeaf, parent);
                    canopyCluster.GetComponent<Collider>().enabled = false;
                }
            }
        }

        private static void CreateWaterfallAndPool(Material water, Material rock, Transform parent)
        {
            CreatePrimitive("RiverPool", PrimitiveType.Cube, new Vector3(-11f, -0.12f, 19f), new Vector3(11f, 0.18f, 16f), water, parent);
            CreatePrimitive("UpperWaterfall", PrimitiveType.Cube, new Vector3(-12f, 2.8f, 26f), new Vector3(4.8f, 6.2f, 1.3f), water, parent);
            CreatePrimitive("LowerWaterfall", PrimitiveType.Cube, new Vector3(-12f, 0.9f, 23f), new Vector3(6.2f, 2.2f, 1.3f), water, parent);
            CreatePrimitive("RiverChannel_01", PrimitiveType.Cube, new Vector3(-3.5f, -0.13f, 19f), new Vector3(5f, 0.16f, 18f), water, parent, new Vector3(0f, 0f, -7f));
            CreatePrimitive("RiverChannel_02", PrimitiveType.Cube, new Vector3(2.8f, -0.13f, 27f), new Vector3(4.2f, 0.16f, 14f), water, parent, new Vector3(0f, 0f, 8f));

            CreatePrimitive("WaterfallCliffLeft", PrimitiveType.Sphere, new Vector3(-17f, 2.5f, 27f), new Vector3(5.5f, 8f, 7f), rock, parent, new Vector3(0f, 0f, -9f));
            CreatePrimitive("WaterfallCliffRight", PrimitiveType.Sphere, new Vector3(-7f, 3.8f, 29f), new Vector3(5.5f, 10f, 8f), rock, parent, new Vector3(0f, 0f, 11f));
            CreatePrimitive("PoolRock_01", PrimitiveType.Sphere, new Vector3(-18f, -0.1f, 16f), new Vector3(3.5f, 2.6f, 3.6f), rock, parent);
            CreatePrimitive("PoolRock_02", PrimitiveType.Sphere, new Vector3(-5f, -0.1f, 20f), new Vector3(3.8f, 2.2f, 3.1f), rock, parent);
            CreatePrimitive("PoolRock_03", PrimitiveType.Sphere, new Vector3(-11f, -0.12f, 10f), new Vector3(3f, 1.7f, 3f), rock, parent);
        }

        private static void CreateAncientLandmark(Material stone, Material accent, Transform parent)
        {
            Vector3 basePosition = new Vector3(8f, 0f, 45f);
            CreatePrimitive("ShrineFoundation", PrimitiveType.Cube, basePosition + new Vector3(0f, 0.45f, 0f), new Vector3(9f, 0.9f, 8f), stone, parent);
            CreatePrimitive("ShrineUpperStep", PrimitiveType.Cube, basePosition + new Vector3(0f, 1.1f, 0f), new Vector3(7.5f, 0.45f, 6.5f), accent, parent);

            for (int index = 0; index < 4; index++)
            {
                float x = index % 2 == 0 ? -2.4f : 2.4f;
                float z = index < 2 ? -1.9f : 1.9f;
                CreatePrimitive("ShrinePillar_" + index, PrimitiveType.Cube,
                    basePosition + new Vector3(x, 2.6f, z), new Vector3(0.8f, 3.2f, 0.8f), stone, parent);
                CreatePrimitive("ShrineCapital_" + index, PrimitiveType.Cube,
                    basePosition + new Vector3(x, 4.25f, z), new Vector3(1.2f, 0.35f, 1.2f), accent, parent);
            }

            CreatePrimitive("ShrineLintel", PrimitiveType.Cube, basePosition + new Vector3(0f, 4.5f, 0f), new Vector3(6.2f, 0.65f, 5.4f), stone, parent);
            CreatePrimitive("ShrineRoof", PrimitiveType.Cube, basePosition + new Vector3(0f, 5.05f, 0f), new Vector3(7.8f, 0.5f, 6.8f), accent, parent);
            CreatePrimitive("ShrineRoofCap", PrimitiveType.Cube, basePosition + new Vector3(0f, 5.65f, 0f), new Vector3(5.6f, 0.35f, 4.8f), stone, parent);

            for (int index = 0; index < 5; index++)
            {
                CreatePrimitive("ShrineStair_" + index, PrimitiveType.Cube,
                    new Vector3(8f, 0.2f + index * 0.22f, 37f + index * 1.25f),
                    new Vector3(4.4f + index * 0.6f, 0.35f, 1.5f), stone, parent);
            }
        }

        private static void CreateForestDetails(Material rock, Material bark, Material foliage, Transform parent)
        {
            System.Random random = new System.Random(803);
            for (int index = 0; index < 38; index++)
            {
                float z = -5f + (float)random.NextDouble() * 56f;
                float x = (float)random.NextDouble() * 42f - 21f;
                if (Mathf.Abs(x) < 6f && z < 35f) continue;

                float size = 0.45f + (float)random.NextDouble() * 1.55f;
                CreatePrimitive("ForestBoulder_" + index, PrimitiveType.Sphere,
                    new Vector3(x, size * 0.32f, z),
                    new Vector3(size * 1.7f, size, size * 1.25f), rock, parent,
                    new Vector3(0f, (float)random.NextDouble() * 360f, (float)random.NextDouble() * 18f));
            }

            for (int index = 0; index < 14; index++)
            {
                float x = -22f + index * 3.3f;
                float z = 8f + (index % 3) * 3.5f;
                CreatePrimitive("FallenRoot_" + index, PrimitiveType.Cylinder,
                    new Vector3(x, 0.35f, z), new Vector3(0.18f, 0.18f, 4f), bark, parent,
                    new Vector3(0f, 0f, 90f + (index % 2) * 13f));
            }
        }

        private static void CreateDirectionalLight()
        {
            GameObject lightObject = new GameObject("WarmCanopySun", typeof(Light));
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.84f, 0.62f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        }

        private static void CreateEnvironmentLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.48f, 0.58f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.31f, 0.39f, 0.27f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.17f, 0.12f);
        }

        private static void CreateForestLightingAndFog()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.54f, 0.64f, 0.58f);
            RenderSettings.fogDensity = 0.008f;
        }

        private static void PlaceForestPlayer()
        {
            GameObject ramaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RamaPrefabPath);
            if (ramaPrefab != null)
            {
                GameObject rama = (GameObject)PrefabUtility.InstantiatePrefab(ramaPrefab);
                rama.name = "Rama_Placeholder";
                rama.transform.position = new Vector3(0f, 0f, -13f);
            }

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CameraController));
            cameraObject.tag = "MainCamera";
            CameraController cameraController = cameraObject.GetComponent<CameraController>();
            SerializedObject cameraSo = new SerializedObject(cameraController);
            InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            cameraSo.FindProperty("_inputActions").objectReferenceValue = inputActions;

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                cameraSo.FindProperty("_target").objectReferenceValue = player.transform;
                cameraSo.FindProperty("_targetOffset").vector3Value = new Vector3(0f, 1.5f, 0f);
                cameraSo.FindProperty("_defaultDistance").floatValue = 12f;
                cameraSo.FindProperty("_aimDistance").floatValue = 8f;

                InteractionController interactionController = player.GetComponent<InteractionController>();
                if (interactionController == null)
                {
                    interactionController = player.AddComponent<InteractionController>();
                }

                SerializedObject interactionSo = new SerializedObject(interactionController);
                interactionSo.FindProperty("_cameraComponent").objectReferenceValue = cameraObject.GetComponent<Camera>();
                interactionSo.FindProperty("_inputActions").objectReferenceValue = inputActions;
                interactionSo.ApplyModifiedPropertiesWithoutUndo();
            }
            cameraSo.ApplyModifiedPropertiesWithoutUndo();

        }

        private static void CreateForestSignpost(Material stone, Material accent, Transform parent)
        {
            CreatePrimitive("TrailMarkerBase", PrimitiveType.Cube, new Vector3(4.5f, 0.65f, 3f), new Vector3(1.2f, 1.3f, 0.8f), stone, parent);
            CreatePrimitive("TrailMarkerTop", PrimitiveType.Cube, new Vector3(4.5f, 1.45f, 3f), new Vector3(1.55f, 0.35f, 1f), accent, parent);
        }
    }
}
