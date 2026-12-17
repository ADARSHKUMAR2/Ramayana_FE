using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Source.Player;

namespace Source.Editor
{
    public static class LankaEnvironmentBuilderEditor
    {
        private const string Root = "Assets/Art/Environment/Lanka";
        private const string ModelPath = Root + "/Models/Lanka_CrownGate.fbx";
        private const string VatikaModelPath = Root + "/Models/Ashoka_Vatika.fbx";
        private const string SitaPrefabPath = "Assets/Prefabs/Characters/Sita_Character.prefab";
        private const string RavanaPrefabPath = "Assets/Prefabs/Enemies/Ravana_Boss.prefab";
        private const string ForestPrefabsFolder = "Assets/Prefabs/Environment/Forest";
        private const string ScenePath = "Assets/Scenes/Lanka_GoldenKingdom.unity";
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        [MenuItem("Project Ayodhya/Lanka/Build Golden Kingdom Scene")]
        public static void Build()
        {
            var palace = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (palace == null)
                throw new InvalidOperationException("Import the Lanka architectural FBX before building the scene.");

            EnsureFolder(Root + "/Materials");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = new GameObject("Lanka • Golden Island").transform;
            var landscape = Group("01 • Mountains and cliffs", world);
            var water = Group("02 • Ocean and cascades", world);
            var royal = Group("03 • Royal citadel", world);
            var city = Group("04 • Residential terraces", world);
            var gardens = Group("05 • Ashoka Vatika", world);
            var interiors = Group("06 • Throne room", world);

            var gold = Mat("Antique Gold", "C9A34E", .62f, .72f);
            var black = Mat("Black Stone", "26252B", .08f, .24f);
            var red = Mat("Royal Red", "791E29", .04f, .34f);
            var sand = Mat("Sandstone", "D5C3A0", 0f, .18f);
            var green = Mat("Forest Green", "244B38", 0f, .16f);
            var ocean = Mat("Ocean Turquoise", "245D6D", .05f, .72f);
            var leaf = Mat("Ashoka Leaves", "345E3D", 0f, .16f);
            var bark = Mat("Palm Bark", "51402A", 0f, .12f);
            var white = Mat("Waterfall Foam", "B2DADE", 0f, .55f);

            Primitive("Ocean", PrimitiveType.Cylinder, water, new Vector3(0,-8,0), new Vector3(440,1,440), ocean, false);
            Terrace(landscape, new Vector3(0,-5,5), new Vector3(175,11,150), black);
            Terrace(landscape, new Vector3(0,0,17), new Vector3(105,7,92), sand);
            Terrace(landscape, new Vector3(0,5,29), new Vector3(59,6,54), black);
            Terrace(landscape, new Vector3(-89,-1,62), new Vector3(64,10,75), black);
            Terrace(landscape, new Vector3(88,1,66), new Vector3(66,12,74), black);
            Terrace(landscape, new Vector3(-72,5,-75), new Vector3(48,8,50), black);
            Terrace(landscape, new Vector3(71,4,-72), new Vector3(47,8,51), black);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(palace, scene);
            model.name = "Crown Gate and Royal Palace";
            model.transform.SetParent(royal, false);
            model.transform.localPosition = new Vector3(0, 11, 28);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var original = renderer.sharedMaterials;
                var mapped = new Material[original.Length];
                for (int i = 0; i < original.Length; i++)
                    mapped[i] = MatchMaterial(original[i]?.name, gold, black, red, sand, green, bark);
                renderer.sharedMaterials = mapped;
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }

            Wall(royal, -56, 39, 112, 5, gold);
            Wall(royal, -56, 94, 112, 5, gold);
            Wall(royal, -56, 39, 55, 5, gold, true);
            Wall(royal, 56, 39, 55, 5, gold, true);
            for (int i = -2; i <= 2; i++)
            {
                Tower(royal, new Vector3(-52 + i * 26, 8, 95), gold, black);
                if (i != 0) Tower(royal, new Vector3(i * 26, 8, -11), gold, black);
            }

            Bridge(landscape, new Vector3(-48,7,52), new Vector3(-86,6,57), sand, gold);
            Bridge(landscape, new Vector3(48,7,52), new Vector3(88,7,58), sand, gold);
            Bridge(landscape, new Vector3(-57,4,-23), new Vector3(-68,9,-71), sand, gold);
            Bridge(landscape, new Vector3(57,4,-22), new Vector3(68,8,-68), sand, gold);
            Bridge(landscape, new Vector3(0,2,-83), new Vector3(0,12,-10), sand, gold);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 4; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        float x = side * (71 + row * 13);
                        float z = 36 + col * 19;
                        House(city, new Vector3(x, 9, z), gold, sand, red);
                    }
                }
                Waterfall(water, new Vector3(side * 109, -1, 20), new Vector3(7, 16, .3f), white);
            }

            InstallVatikaContent(gardens, scene);
            InstallLankaSurroundings(world, scene);

            BuildThroneRoom(interiors, gold, black, red, sand);
            CreateLighting();
            Camera camera = new GameObject("Lanka Preview Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0,65,-132);
            camera.transform.LookAt(new Vector3(0,23,27));
            camera.fieldOfView = 48;
            camera.farClipPlane = 700;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Lanka scene created at " + ScenePath);
        }

        [MenuItem("Project Ayodhya/Lanka/Populate Lanka Surroundings")]
        public static void PopulateLankaSurroundings()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Exit Play Mode before populating Lanka surroundings.");
                return;
            }

            Scene targetScene = SceneManager.GetActiveScene();
            bool openedHere = targetScene.path != ScenePath;
            if (openedHere)
            {
                targetScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            Transform world = FindInScene(targetScene, "Lanka • Golden Island");
            if (world == null)
            {
                Debug.LogError("Could not find 'Lanka • Golden Island' root in " + ScenePath);
                return;
            }

            InstallLankaSurroundings(world, targetScene);
            EditorSceneManager.MarkSceneDirty(targetScene);
            EditorSceneManager.SaveScene(targetScene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Project Ayodhya] Populated Lanka surroundings (trees, ancient landmarks, Ravana statues) cleanly.");
        }

        private static void InstallLankaSurroundings(Transform world, Scene targetScene)
        {
            const string groupName = "07 • Grand Surroundings & Statues";
            Transform existing = world.Find(groupName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            Transform surroundings = Group(groupName, world);
            Material gold = Mat("Antique Gold", "C9A34E", .62f, .72f);
            Material black = Mat("Black Stone", "26252B", .08f, .24f);
            Material sand = Mat("Sandstone", "D5C3A0", 0f, .18f);
            Material red = Mat("Royal Red", "791E29", .04f, .34f);
            Material bark = Mat("Palm Bark", "51402A", 0f, .12f);
            Material leaf = Mat("Ashoka Leaves", "345E3D", 0f, .16f);
            Material flame = Mat("Vatika Lamp Glow", "FFB55E", .12f, .68f);
            Material bronzeStatue = Mat("Ravana Bronze Statue", "8C6A2E", .78f, .58f);

            // 1. Monumental 10-headed Ravana Statues on stepped pedestals
            Transform statuesGroup = Group("Ravana Statues", surroundings);
            SpawnRavanaStatue(statuesGroup, targetScene, "Ravana_Statue_Causeway_West", new Vector3(-14f, 7f, -14f), 180f, 3.0f, black, gold, flame, bronzeStatue);
            SpawnRavanaStatue(statuesGroup, targetScene, "Ravana_Statue_Causeway_East", new Vector3(14f, 7f, -14f), 180f, 3.0f, black, gold, flame, bronzeStatue);
            SpawnRavanaStatue(statuesGroup, targetScene, "Ravana_Statue_Court_West", new Vector3(-34f, 7f, 12f), 90f, 2.7f, black, gold, flame, bronzeStatue);
            SpawnRavanaStatue(statuesGroup, targetScene, "Ravana_Statue_Court_East", new Vector3(34f, 7f, 12f), -90f, 2.7f, black, gold, flame, bronzeStatue);
            SpawnRavanaStatue(statuesGroup, targetScene, "Ravana_Statue_Colossus_SouthEast", new Vector3(71f, 12f, -68f), 195f, 4.4f, black, gold, flame, bronzeStatue);

            // 2. Ancient Lankan Landmarks, Pavilions, Torana Gates & Obelisks
            Transform landmarksGroup = Group("Ancient Landmarks", surroundings);
            Pavilion(landmarksGroup, new Vector3(-54f, 6f, -24f), sand, gold);
            Pavilion(landmarksGroup, new Vector3(54f, 6f, -24f), sand, gold);
            Pavilion(landmarksGroup, new Vector3(-66f, 6f, 12f), sand, gold);
            Pavilion(landmarksGroup, new Vector3(66f, 6f, 12f), sand, gold);

            BuildToranaGate(landmarksGroup, new Vector3(0f, 7f, -20f), 14f, 10.5f, gold, black, flame);
            BuildToranaGate(landmarksGroup, new Vector3(0f, 6f, -44f), 12f, 9.5f, gold, black, flame);

            BuildAncientObelisk(landmarksGroup, new Vector3(-36f, 7f, -14f), gold, black, flame);
            BuildAncientObelisk(landmarksGroup, new Vector3(36f, 7f, -14f), gold, black, flame);
            BuildAncientObelisk(landmarksGroup, new Vector3(-44f, 6f, -42f), gold, black, flame);
            BuildAncientObelisk(landmarksGroup, new Vector3(44f, 6f, -42f), gold, black, flame);

            BuildSteppedLankaShrine(landmarksGroup, new Vector3(71f, 12f, -86f), black, gold, red, flame);
            BuildSteppedLankaShrine(landmarksGroup, new Vector3(-72f, 6f, -12f), black, gold, red, flame);

            // 3. Tropical Jungle Canopy, Royal Palms, Mossy Boulders & Ferns
            PopulateIslandFoliage(surroundings, targetScene, bark, leaf);
        }

        private static void SpawnRavanaStatue(
            Transform parent,
            Scene scene,
            string statueName,
            Vector3 groundPos,
            float yaw,
            float statueScale,
            Material stone,
            Material gold,
            Material flame,
            Material bronze)
        {
            Transform holder = Group(statueName, parent);
            holder.position = groundPos;
            holder.rotation = Quaternion.Euler(0f, yaw, 0f);

            float plinthScale = Mathf.Max(1f, statueScale * 0.42f);
            Primitive("Statue Base Tier 1", PrimitiveType.Cube, holder, new Vector3(0f, 0.45f, 0f), new Vector3(4.6f * plinthScale, 0.9f, 4.6f * plinthScale), stone, true);
            Primitive("Statue Base Tier 2", PrimitiveType.Cube, holder, new Vector3(0f, 1.25f, 0f), new Vector3(3.4f * plinthScale, 0.7f, 3.4f * plinthScale), gold, true);
            Primitive("Statue Pedestal", PrimitiveType.Cylinder, holder, new Vector3(0f, 2.0f, 0f), new Vector3(2.4f * plinthScale, 0.45f, 2.4f * plinthScale), stone, true);

            // Four corner flame braziers around the statue plinth
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 bPos = new Vector3(sx * 1.9f * plinthScale, 0.9f, sz * 1.9f * plinthScale);
                    Primitive("Brazier Stand", PrimitiveType.Cylinder, holder, bPos + Vector3.up * 0.45f, new Vector3(0.45f, 0.45f, 0.45f), gold, false);
                    Primitive("Brazier Flame", PrimitiveType.Sphere, holder, bPos + Vector3.up * 1.05f, new Vector3(0.55f, 0.75f, 0.55f), flame, false);
                }
            }

            GameObject ravanaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RavanaPrefabPath);
            if (ravanaPrefab != null)
            {
                GameObject statue = (GameObject)PrefabUtility.InstantiatePrefab(ravanaPrefab, scene);
                statue.name = statueName + "_Model";
                statue.transform.SetParent(holder, false);
                statue.transform.localPosition = new Vector3(0f, 2.45f, 0f);
                statue.transform.localRotation = Quaternion.identity;
                statue.transform.localScale = Vector3.one * statueScale;

                foreach (MonoBehaviour mb in statue.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                foreach (Collider col in statue.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                CharacterController cc = statue.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                Animator anim = statue.GetComponent<Animator>();
                if (anim != null) anim.enabled = false;

                foreach (Renderer r in statue.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string mName = mats[i] != null ? mats[i].name.ToLowerInvariant() : string.Empty;
                        mats[i] = (mName.Contains("gold") || mName.Contains("chandrahas")) ? gold : bronze;
                    }
                    r.sharedMaterials = mats;
                }
            }
        }

        private static void BuildToranaGate(
            Transform parent, Vector3 pos, float span, float height, Material gold, Material black, Material flame)
        {
            Transform gate = Group("Lanka Torana Gate", parent);
            gate.position = pos;
            float half = span * 0.5f;

            for (int side = -1; side <= 1; side += 2)
            {
                float px = side * half;
                Primitive("Torana Plinth", PrimitiveType.Cube, gate, new Vector3(px, 0.75f, 0f), new Vector3(2.4f, 1.5f, 2.4f), black, true);
                Primitive("Torana Pillar", PrimitiveType.Cylinder, gate, new Vector3(px, height * 0.5f + 0.6f, 0f), new Vector3(1.15f, height * 0.5f, 1.15f), gold, true);
                Primitive("Torana Finial", PrimitiveType.Sphere, gate, new Vector3(px, height + 1.4f, 0f), new Vector3(1.25f, 1.5f, 1.25f), flame, false);
            }

            Primitive("Torana Lower Lintel", PrimitiveType.Cube, gate, new Vector3(0f, height - 0.6f, 0f), new Vector3(span + 3.6f, 1.1f, 1.8f), black, false);
            Primitive("Torana Upper Arch", PrimitiveType.Cube, gate, new Vector3(0f, height + 0.75f, 0f), new Vector3(span + 5.0f, 1.0f, 2.2f), gold, false);
            Primitive("Torana Crown Kalash", PrimitiveType.Cylinder, gate, new Vector3(0f, height + 2.1f, 0f), new Vector3(1.4f, 1.1f, 1.4f), gold, false);
        }

        private static void BuildAncientObelisk(Transform parent, Vector3 pos, Material gold, Material black, Material flame)
        {
            Transform obelisk = Group("Lanka Stambha Obelisk", parent);
            obelisk.position = pos;
            Primitive("Obelisk Base", PrimitiveType.Cube, obelisk, new Vector3(0f, 0.7f, 0f), new Vector3(3.4f, 1.4f, 3.4f), black, true);
            Primitive("Obelisk Shaft", PrimitiveType.Cube, obelisk, new Vector3(0f, 5.2f, 0f), new Vector3(1.5f, 7.6f, 1.5f), gold, true);
            Primitive("Obelisk Ring", PrimitiveType.Cube, obelisk, new Vector3(0f, 9.2f, 0f), new Vector3(2.2f, 0.7f, 2.2f), black, false);
            Primitive("Obelisk Flame", PrimitiveType.Sphere, obelisk, new Vector3(0f, 10.6f, 0f), new Vector3(1.4f, 1.8f, 1.4f), flame, false);
        }

        private static void BuildSteppedLankaShrine(Transform parent, Vector3 pos, Material black, Material gold, Material red, Material flame)
        {
            Transform shrine = Group("Ancient Lanka Shrine", parent);
            shrine.position = pos;
            Primitive("Shrine Platform", PrimitiveType.Cube, shrine, new Vector3(0f, 0.75f, 0f), new Vector3(11f, 1.5f, 11f), black, true);
            Primitive("Shrine Sanctum", PrimitiveType.Cube, shrine, new Vector3(0f, 3.5f, 0f), new Vector3(7.2f, 4.0f, 7.2f), red, true);
            Primitive("Shrine Tier 1", PrimitiveType.Cube, shrine, new Vector3(0f, 6.2f, 0f), new Vector3(5.6f, 1.4f, 5.6f), gold, false);
            Primitive("Shrine Tier 2", PrimitiveType.Cube, shrine, new Vector3(0f, 7.6f, 0f), new Vector3(3.6f, 1.4f, 3.6f), gold, false);
            Primitive("Shrine Dome", PrimitiveType.Sphere, shrine, new Vector3(0f, 9.1f, 0f), new Vector3(2.8f, 2.2f, 2.8f), gold, false);
            Primitive("Shrine Kalash", PrimitiveType.Sphere, shrine, new Vector3(0f, 10.6f, 0f), new Vector3(0.75f, 1.1f, 0.75f), flame, false);
        }

        private static void PopulateIslandFoliage(Transform parent, Scene scene, Material bark, Material leaf)
        {
            Transform flora = Group("Island Trees & Flora", parent);
            GameObject[] treePrefabs =
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_BanyanGiant.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_SalCanopy.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_MossyJungle.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_TreeFern.prefab")
            };
            GameObject fernPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_FernCluster.prefab");
            GameObject boulderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_MossyBoulder.prefab");

            List<GameObject> validTrees = new List<GameObject>();
            foreach (GameObject p in treePrefabs)
            {
                if (p != null) validTrees.Add(p);
            }

            System.Random rng = new System.Random(606);
            List<Vector2> placed = new List<Vector2>(160);

            // Outer main black-stone island rim (y = 6.0) + sandstone promenade edge (y = 7.0)
            for (int i = 0; i < 420 && placed.Count < 96; i++)
            {
                float x = Mathf.Lerp(-82f, 82f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-66f, 76f, (float)rng.NextDouble());

                // Must lie inside outer island oval (center (0, 5), rx=84, rz=72)
                float outerNorm = ((x * x) / (82f * 82f)) + (((z - 5f) * (z - 5f)) / (70f * 70f));
                if (outerNorm > 0.94f) continue;

                // Keep central palace citadel, walls, and main southern causeway clear
                if (x > -58f && x < 58f && z > -2f && z < 96f) continue;
                if (Mathf.Abs(x) < 12f && z < 0f) continue;
                // Keep side bridge corridors clear
                if (Mathf.Abs(z - 54f) < 9f && Mathf.Abs(x) > 45f) continue;
                if (z < -18f && Mathf.Abs(x) > 44f && Mathf.Abs(x) < 76f) continue;

                if (IsTooClose(placed, x, z, 7.5f)) continue;

                float innerNorm = ((x * x) / (51f * 51f)) + (((z - 17f) * (z - 17f)) / (45f * 45f));
                float y = innerNorm <= 0.95f ? 7.0f : 6.0f;

                if (validTrees.Count > 0 && rng.NextDouble() < 0.78)
                {
                    GameObject src = validTrees[rng.Next(validTrees.Count)];
                    GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(src, scene);
                    tree.transform.SetParent(flora, false);
                    tree.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                    tree.transform.localScale = Vector3.one * (1.15f + (float)rng.NextDouble() * 0.65f);
                }
                else
                {
                    Palm(flora, new Vector3(x, y, z), bark, leaf);
                }

                placed.Add(new Vector2(x, z));

                if (fernPrefab != null && rng.NextDouble() < 0.55)
                {
                    GameObject fern = (GameObject)PrefabUtility.InstantiatePrefab(fernPrefab, scene);
                    fern.transform.SetParent(flora, false);
                    fern.transform.SetPositionAndRotation(
                        new Vector3(x + Mathf.Lerp(-2f, 2f, (float)rng.NextDouble()), y, z + Mathf.Lerp(-2f, 2f, (float)rng.NextDouble())),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                    fern.transform.localScale = Vector3.one * 1.4f;
                }
            }

            // Southeast citadel island & outer cliff boulders/trees (y = 12.0)
            for (int i = 0; i < 60; i++)
            {
                float angle = (i / 18f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
                float r = 13f + (float)rng.NextDouble() * 7.5f;
                float x = 71f + Mathf.Cos(angle) * r;
                float z = -72f + Mathf.Sin(angle) * r;
                if (z < -80f && Mathf.Abs(x - 71f) < 8f) continue; // Keep shrine clear
                if (IsTooClose(placed, x, z, 6.2f)) continue;

                if (validTrees.Count > 0 && rng.NextDouble() < 0.7)
                {
                    GameObject src = validTrees[rng.Next(validTrees.Count)];
                    GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(src, scene);
                    tree.transform.SetParent(flora, false);
                    tree.transform.SetPositionAndRotation(new Vector3(x, 12f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                    tree.transform.localScale = Vector3.one * (1.1f + (float)rng.NextDouble() * 0.5f);
                }
                else
                {
                    Palm(flora, new Vector3(x, 12f, z), bark, leaf);
                }
                placed.Add(new Vector2(x, z));
            }

            if (boulderPrefab != null)
            {
                Vector3[] rockClusters =
                {
                    new Vector3(-24f, 6f, -32f), new Vector3(24f, 6f, -32f),
                    new Vector3(-48f, 6f, -6f), new Vector3(48f, 6f, -6f),
                    new Vector3(-68f, 6f, 24f), new Vector3(68f, 6f, 24f),
                    new Vector3(58f, 12f, -60f), new Vector3(84f, 12f, -62f)
                };
                for (int i = 0; i < rockClusters.Length; i++)
                {
                    GameObject rock = (GameObject)PrefabUtility.InstantiatePrefab(boulderPrefab, scene);
                    rock.transform.SetParent(flora, false);
                    rock.transform.SetPositionAndRotation(rockClusters[i] - Vector3.up * 0.25f, Quaternion.Euler(0f, i * 47f, 0f));
                    rock.transform.localScale = Vector3.one * 2.4f;
                }
            }
        }

        private static bool IsTooClose(List<Vector2> placed, float x, float z, float minDist)
        {
            float sq = minDist * minDist;
            for (int i = 0; i < placed.Count; i++)
            {
                float dx = placed[i].x - x;
                float dz = placed[i].y - z;
                if (dx * dx + dz * dz < sq) return true;
            }
            return false;
        }

        [MenuItem("Project Ayodhya/Lanka/Install Blender Ashoka Vatika")]
        public static void InstallBlenderAshokaVatika()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Exit Play Mode before installing the Blender Ashoka Vatika.");
                return;
            }

            Scene previousScene = SceneManager.GetActiveScene();
            Scene targetScene = SceneManager.GetSceneByPath(ScenePath);
            bool openedAdditively = !targetScene.IsValid() || !targetScene.isLoaded;
            try
            {
                if (openedAdditively)
                    targetScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                SceneManager.SetActiveScene(targetScene);

                Transform garden = FindInScene(targetScene, "Lanka • Golden Island/05 • Ashoka Vatika");
                if (garden == null)
                {
                    Debug.LogError("The existing Lanka scene has no Ashoka Vatika group. Open or rebuild Lanka before installing the garden.");
                    return;
                }

                InstallVatikaContent(garden, targetScene);
                EditorSceneManager.MarkSceneDirty(targetScene);
                EditorSceneManager.SaveScene(targetScene);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("Installed the Blender Ashoka Vatika and Sita into the existing Lanka scene.");
            }
            finally
            {
                if (openedAdditively && targetScene.IsValid() && targetScene.isLoaded)
                    EditorSceneManager.CloseScene(targetScene, true);
                if (previousScene.IsValid() && previousScene.isLoaded)
                    SceneManager.SetActiveScene(previousScene);
            }
        }

        private static void InstallVatikaContent(Transform garden, Scene targetScene)
        {
            GameObject vatikaAsset = AssetDatabase.LoadAssetAtPath<GameObject>(VatikaModelPath);
            if (vatikaAsset == null)
                throw new InvalidOperationException("Import the Blender Ashoka Vatika FBX before installing it: " + VatikaModelPath);

            GameObject sitaAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SitaPrefabPath);
            if (sitaAsset == null)
                throw new InvalidOperationException("The existing Sita character prefab is missing: " + SitaPrefabPath);

            for (int i = garden.childCount - 1; i >= 0; i--)
            {
                Transform child = garden.GetChild(i);
                if (IsReplaceableVatikaContent(child.name))
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            GameObject model = PrefabUtility.InstantiatePrefab(vatikaAsset, targetScene) as GameObject;
            if (model == null)
                throw new InvalidOperationException("Unity could not instantiate the Ashoka Vatika FBX.");
            model.name = "Ashoka Vatika Blender Garden";
            model.transform.SetParent(garden, false);
            model.transform.localPosition = new Vector3(-76f, 14f, -79f);
            // The Blender FBX imports with its local Z-up content rotated into Unity's Y-up space.
            // Keep the installed garden horizontal and its structures upright in the Lanka scene.
            model.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            model.transform.localScale = Vector3.one;
            ApplyVatikaMaterials(model);

            GameObject sita = PrefabUtility.InstantiatePrefab(sitaAsset, targetScene) as GameObject;
            if (sita == null)
                throw new InvalidOperationException("Unity could not instantiate the existing Sita character prefab.");
            sita.name = "Sita in Ashoka Vatika";
            sita.transform.SetParent(garden, false);
            sita.transform.localPosition = new Vector3(-83.5f, 14.96f, -81.25f);
            sita.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            sita.transform.localScale = Vector3.one;
            CharacterController characterController = sita.GetComponent<CharacterController>();
            if (characterController != null) characterController.enabled = false;
            SitaAnimationDriver animationDriver = sita.GetComponent<SitaAnimationDriver>();
            if (animationDriver != null)
            {
                SerializedObject serializedDriver = new SerializedObject(animationDriver);
                SerializedProperty initialPose = serializedDriver.FindProperty("_initialPose");
                if (initialPose != null) initialPose.enumValueIndex = (int)SitaPoseState.Namaste;
                serializedDriver.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(garden.gameObject);
        }

        private static bool IsReplaceableVatikaContent(string objectName)
        {
            return objectName == "Carved island elevation" || objectName == "Lotus Pond" ||
                   objectName == "Lotus Leaf" || objectName.StartsWith("Pavilion ") ||
                   objectName.StartsWith("Palm trunk") || objectName.StartsWith("Palm frond") ||
                   objectName == "Ashoka Vatika Blender Garden" || objectName == "Sita in Ashoka Vatika";
        }

        private static Transform FindInScene(Scene scene, string path)
        {
            string[] parts = path.Split('/');
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != parts[0]) continue;
                Transform current = root.transform;
                for (int i = 1; i < parts.Length; i++)
                {
                    Transform next = null;
                    for (int c = 0; c < current.childCount; c++)
                        if (current.GetChild(c).name == parts[i]) { next = current.GetChild(c); break; }
                    current = next;
                    if (current == null) break;
                }
                if (current != null && current.name == parts[parts.Length - 1]) return current;
            }
            return null;
        }

        private static void ApplyVatikaMaterials(GameObject model)
        {
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] mapped = renderer.sharedMaterials;
                for (int i = 0; i < mapped.Length; i++)
                    mapped[i] = VatikaMaterial(mapped[i] != null ? mapped[i].name : string.Empty);
                renderer.sharedMaterials = mapped;
            }
        }

        private static Material VatikaMaterial(string sourceName)
        {
            string name = (sourceName ?? string.Empty).ToLowerInvariant();
            if (name.Contains("sandstone")) return Mat("Sandstone", "D5C3A0", 0f, .18f);
            if (name.Contains("black stone")) return Mat("Black Stone", "26252B", .08f, .24f);
            if (name.Contains("gold")) return Mat("Antique Gold", "C9A34E", .62f, .72f);
            if (name.Contains("forest green")) return Mat("Forest Green", "244B38", 0f, .16f);
            if (name.Contains("ashoka leaves")) return Mat("Ashoka Leaves", "345E3D", 0f, .16f);
            if (name.Contains("sunlit leaves")) return Mat("Ashoka Sunlit Leaves", "63834B", 0f, .18f);
            if (name.Contains("water")) return Mat(name.Contains("glint") ? "Waterfall Foam" : "Ocean Turquoise",
                name.Contains("glint") ? "B2DADE" : "245D6D", name.Contains("glint") ? 0f : .05f,
                name.Contains("glint") ? .55f : .72f);
            if (name.Contains("lotus petal")) return Mat("Vatika Lotus Petal", "D88D91", .04f, .49f);
            if (name.Contains("ashoka blossom")) return Mat("Ashoka Blossom", "A94038", 0f, .43f);
            if (name.Contains("bark")) return Mat("Palm Bark", "51402A", 0f, .12f);
            if (name.Contains("red")) return Mat("Royal Red", "791E29", .04f, .34f);
            if (name.Contains("flame")) return Mat("Vatika Lamp Glow", "FFB55E", .12f, .68f);
            return Mat("Sandstone", "D5C3A0", 0f, .18f);
        }

        private static void EnsureFolder(string path)
        {
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\','/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
        private static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
        private static Material Mat(string name, string hex, float metallic, float smooth)
        {
            string path = Root + "/Materials/" + name.Replace(' ', '_') + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.name = name;
                AssetDatabase.CreateAsset(material, path);
            }
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smooth);
            material.enableInstancing = true;
            return Materials[name] = material;
        }
        private static Material MatchMaterial(string name, Material gold, Material black, Material red, Material sand, Material green, Material bark)
        {
            string n = (name ?? "").ToLowerInvariant();
            if (n.Contains("red") || n.Contains("vermilion")) return red;
            if (n.Contains("forest") || n.Contains("leaf")) return green;
            if (n.Contains("teak") || n.Contains("wood")) return bark;
            if (n.Contains("basalt") || n.Contains("shadow") || n.Contains("slate")) return black;
            if (n.Contains("sand") || n.Contains("ivory")) return sand;
            return gold;
        }
        private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }
        private static void Terrace(Transform parent, Vector3 center, Vector3 size, Material material)
        {
            Primitive("Carved island elevation", PrimitiveType.Cylinder, parent, center, size, material, true);
        }
        private static void Wall(Transform parent, float x, float z, float length, float height, Material material, bool alongZ = false)
        {
            var wall = Primitive("Fortress wall", PrimitiveType.Cube, parent,
                new Vector3(x,12 + height/2,z), new Vector3(length,height,2.6f), material, true);
            if (alongZ) wall.transform.rotation = Quaternion.Euler(0,90,0);
            for (int i=0; i<Mathf.RoundToInt(length/3); i++)
            {
                float offset = -length/2 + (i+.5f)*3;
                var p = alongZ ? new Vector3(x,12+height+.6f,z+offset) : new Vector3(x+offset,12+height+.6f,z);
                Primitive("Wall merlon", PrimitiveType.Cube, parent, p, new Vector3(1.8f,1.2f,3), material, false);
            }
        }
        private static void Tower(Transform parent, Vector3 position, Material gold, Material black)
        {
            Primitive("Watchtower base", PrimitiveType.Cylinder,parent,position+Vector3.up*6,new Vector3(7,6,7),black,true);
            Primitive("Watchtower crown", PrimitiveType.Cylinder,parent,position+Vector3.up*12,new Vector3(8,1,8),gold,false);
            Primitive("Watchtower shikhara", PrimitiveType.Cylinder,parent,position+Vector3.up*15,new Vector3(5,2,5),gold,false);
        }
        private static void Bridge(Transform parent, Vector3 a, Vector3 b, Material stone, Material gold)
        {
            var center = (a+b)*.5f;
            float length = Vector3.Distance(a,b);
            var bridge = Primitive("Stone bridge",PrimitiveType.Cube,parent,center,new Vector3(5,.8f,length),stone,true);
            bridge.transform.rotation=Quaternion.LookRotation(b-a);
            for(int side=-1;side<=1;side+=2)
            {
                var rail=Primitive("Carved bridge parapet",PrimitiveType.Cube,parent,center+bridge.transform.right*(side*2.35f)+Vector3.up*.8f,new Vector3(.35f,1,length),gold,false);
                rail.transform.rotation=bridge.transform.rotation;
            }
        }
        private static void House(Transform parent, Vector3 p, Material gold, Material sand, Material red)
        {
            Primitive("Residence court",PrimitiveType.Cube,parent,p+Vector3.up*2.5f,new Vector3(8,5,8),sand,true);
            Primitive("Residence cornice",PrimitiveType.Cube,parent,p+Vector3.up*5.2f,new Vector3(9,.5f,9),gold,false);
            Primitive("Residence upper tier",PrimitiveType.Cube,parent,p+Vector3.up*6.7f,new Vector3(5,2.5f,5),sand,false);
            Primitive("Residence roof",PrimitiveType.Cylinder,parent,p+Vector3.up*8.3f,new Vector3(5.5f,1.4f,5.5f),gold,false);
            Primitive("Red entrance",PrimitiveType.Cube,parent,p+new Vector3(0,1.5f,-4.05f),new Vector3(2,3,.15f),red,false);
        }
        private static void Waterfall(Transform parent, Vector3 p, Vector3 size, Material white)
        {
            Primitive("Cliff waterfall",PrimitiveType.Cube,parent,p,size,white,false);
        }
        private static void Pavilion(Transform parent, Vector3 p, Material sand, Material gold)
        {
            Primitive("Pavilion platform",PrimitiveType.Cylinder,parent,p,new Vector3(7,.5f,7),sand,true);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                Primitive("Pavilion pillar",PrimitiveType.Cylinder,parent,p+new Vector3(Mathf.Cos(a)*5,3,Mathf.Sin(a)*5),new Vector3(.45f,2.8f,.45f),gold,false);
            }
            Primitive("Pavilion chhatri",PrimitiveType.Cylinder,parent,p+Vector3.up*6.3f,new Vector3(7,1.1f,7),gold,false);
        }
        private static void Palm(Transform parent, Vector3 p, Material bark, Material leaf)
        {
            Primitive("Palm trunk",PrimitiveType.Cylinder,parent,p+Vector3.up*3,new Vector3(.35f,3,.35f),bark,false);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                var frond=Primitive("Palm frond",PrimitiveType.Cube,parent,p+new Vector3(Mathf.Cos(a)*2.3f,6,Mathf.Sin(a)*2.3f),new Vector3(.6f,.12f,5),leaf,false);
                frond.transform.rotation=Quaternion.Euler(12,a*Mathf.Rad2Deg+90,0);
            }
        }
        private static void BuildThroneRoom(Transform parent, Material gold, Material black, Material red, Material sand)
        {
            Vector3 p=new Vector3(175,3,35);
            Primitive("Throne hall floor",PrimitiveType.Cube,parent,p,new Vector3(34,1,48),black,true);
            Primitive("Royal carpet",PrimitiveType.Cube,parent,p+new Vector3(0,.55f,-2),new Vector3(5,.06f,43),red,false);
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<5;i++)
                    Primitive("Throne hall pillar",PrimitiveType.Cylinder,parent,p+new Vector3(side*13,5,-17+i*9),new Vector3(1.1f,4.5f,1.1f),gold,false);
            Primitive("Dais",PrimitiveType.Cube,parent,p+new Vector3(0,1,18),new Vector3(10,2,7),sand,true);
            Primitive("Golden throne seat",PrimitiveType.Cube,parent,p+new Vector3(0,3,18),new Vector3(4,2,3),gold,false);
            Primitive("Golden throne back",PrimitiveType.Cube,parent,p+new Vector3(0,5,19.5f),new Vector3(5,6,1),gold,false);
        }
        private static void CreateLighting()
        {
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.48f,.39f,.31f);
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.54f,.56f,.55f);
            RenderSettings.fogDensity=.0018f;
            var sun=new GameObject("Sunset light").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.color=new Color(1,.72f,.45f);
            sun.intensity=1.65f;
            sun.transform.rotation=Quaternion.Euler(39,-32,0);
        }
    }
}
