using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Source.Combat;
using Source.Interaction;
using Source.Player;
using Source.Quests;
using Source.UI;

namespace Source.Editor
{
    public static class Chapter6SetupEditor
    {
        public const string ScenePath = "Assets/Scenes/Chapter6_GoldenDeception.unity";
        const string Folder = "Assets/Art/Chapter6";
        static readonly QuestObjectiveId[] Ids = { QuestObjectiveId.HearGoldenDeerRequest, QuestObjectiveId.PursueGoldenDeer, QuestObjectiveId.WitnessSitaAbduction, QuestObjectiveId.ReturnToEmptyHermitage, QuestObjectiveId.FollowAbductionTrail, QuestObjectiveId.HearJatayuTestimony };
        static readonly string[] Descriptions = { "Speak with Sita at the hermitage", "Hunt the deer north of the hut and defeat Maricha", "Protect Sita as Jatayu", "Return to the empty hermitage", "Inspect the scattered ornaments on the southern trail", "Find Jatayu and hear his testimony" };
        static void Set(Object target, string name, Object value) { var s = new SerializedObject(target); s.FindProperty(name).objectReferenceValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
        static void Str(SerializedObject s, string name, string value) => s.FindProperty(name).stringValue = value;
        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }
        [MenuItem("Project Ayodhya/Build Chapter 6 Golden Deception")]
        public static void Build()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Exit Play Mode before building Chapter 6.");
            if (EditorSceneManager.GetActiveScene().isDirty) throw new System.InvalidOperationException("Save the current scene before building Chapter 6.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) throw new System.InvalidOperationException("Chapter 6 already exists. Open it to edit it without replacing changes.");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art", "Chapter6");
            AssetDatabase.CopyAsset("Assets/Scenes/Chapter5_Forest.unity", ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Label" || root.name == "Chapter5ForestCutscene") Object.DestroyImmediate(root);
            // Remove previous chapter objectives and actors only from the copied scene.
            foreach (var b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (b == null) continue;
                string n = b.GetType().Name;
                if (b is Interactable || b is ObjectiveZoneTrigger || b is MultiStepObjectiveTracker || b is ObjectiveOnDefeat || b is ObjectiveVisibilityGate || b is SpecialArrowPickup || n.Contains("Chapter5") || n == "InteractableVfxFeedback") Object.DestroyImmediate(b);
            }
            var rama = Object.FindAnyObjectByType<PlayerController>().transform;
            var sitaOld = Object.FindObjectsByType<SitaAnimationDriver>(FindObjectsInactive.Include).FirstOrDefault();
            Transform sita = sitaOld != null ? sitaOld.transform : null;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t == null || t == rama || t.IsChildOf(rama)) continue;
                if (t.name.StartsWith("NPC_") || t.name.Contains("Rakshasa") || t.name.StartsWith("Tracker_") || t.name.Contains("SuryaArrowPickup"))
                    if (t.parent == null || !t.parent.name.StartsWith("NPC_")) Object.DestroyImmediate(t.gameObject);
            }
            sita = Actor("Sita_Chapter6", "Assets/Prefabs/Characters/Sita_Character.prefab", new Vector3(-2.3f, 0, 8.2f));
            var laksh = Actor("Lakshmana_Chapter6", "Assets/Prefabs/Characters/Lakshmana_Character.prefab", new Vector3(2.3f, 0, 8));
            var ravana = Actor("Ravana_Chapter6", "Assets/Prefabs/Enemies/Ravana_Boss.prefab", new Vector3(0, 0, 12));
            foreach (var b in ravana.GetComponentsInChildren<MonoBehaviour>()) b.enabled = false;
            foreach (var c in ravana.GetComponentsInChildren<Collider>()) c.enabled = false;
            ravana.gameObject.SetActive(false);
            var ravanaSage = CreateSageDisguiseActor();
            var quest = Asset<QuestDefinition>("Assets/GameData/Story/Quests/QuestDefinition_Chapter6.asset");
            var qs = new SerializedObject(quest);
            qs.FindProperty("_raiderPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab");
            Str(qs, "_questId", "ch6-golden-deception"); Str(qs, "_title", "The Golden Deception"); Str(qs, "_sceneName", "Chapter6_GoldenDeception");
            Str(qs, "_summary", "Pursue Maricha's golden illusion, return to the empty hermitage and follow the trail to Jatayu.");
            var objectives = qs.FindProperty("_objectives"); objectives.arraySize = Ids.Length;
            for (int i = 0; i < Ids.Length; i++) { var o = objectives.GetArrayElementAtIndex(i); o.FindPropertyRelative("_objectiveId").intValue = (int)Ids[i]; o.FindPropertyRelative("_description").stringValue = Descriptions[i]; o.FindPropertyRelative("_completionType").intValue = i == 1 ? 1 : i == 2 ? 4 : i == 3 ? 2 : 0; }
            qs.ApplyModifiedPropertiesWithoutUndo();
            var chapter = Asset<ChapterDefinition>("Assets/GameData/Story/Chapters/ChapterDefinition_Chapter6.asset");
            var cs = new SerializedObject(chapter); Str(cs, "_chapterId", "ch6-golden-deception"); cs.FindProperty("_chapterNumber").intValue = 6; Str(cs, "_title", "The Golden Deception");
            Str(cs, "_synopsis", "In the quiet groves of Panchavati, an extraordinary golden deer draws Sita's gaze. Beneath its jewel-bright appearance hides Maricha, sent by Ravana to lure Rama away from the hermitage.\n\nFollow the elusive creature through the forest and uncover the deception. A false cry divides the companions, leaving the hermitage vulnerable as Ravana approaches.\n\nReturn to find Sita missing, search the southern trail for signs of her passage, and discover the wounded Jatayu, whose courageous stand reveals the direction of her captor's flight.");
            Str(cs, "_completionSummary", "Jatayu reveals that Ravana carried Sita south. Rama honours the fallen protector and resolves to find her. The search continues beyond Panchavati.");
            cs.FindProperty("_mainQuests").arraySize = 1; cs.FindProperty("_mainQuests").GetArrayElementAtIndex(0).objectReferenceValue = quest; cs.ApplyModifiedPropertiesWithoutUndo();
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/GameData/Story/Campaigns/RamayanaCampaign.asset");
            var cas = new SerializedObject(campaign); var chapters = cas.FindProperty("_chapters"); chapters.InsertArrayElementAtIndex(chapters.arraySize); chapters.GetArrayElementAtIndex(chapters.arraySize - 1).objectReferenceValue = chapter; cas.ApplyModifiedPropertiesWithoutUndo();
            var qm = Object.FindAnyObjectByType<QuestManager>(); Set(qm, "_questDefinition", quest);
            var ctrl = new GameObject("Chapter6_Story").AddComponent<Chapter6DeceptionController>(); ctrl.quest = qm; ctrl.rama = rama; ctrl.sita = sita; ctrl.lakshmana = laksh; ctrl.ravana = ravana; ctrl.ravanaSage = ravanaSage;
            ctrl.sageWalkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/Characters/Rama/Animations/Rama_Walk.anim");
            InstallPushpakaVimana(ctrl, scene);
            var gold = Mat("Maricha_Gold", new Color(.95f, .63f, .15f));
            var dark = Mat("Jatayu_Feathers", new Color(.34f, .16f, .075f));
            var cream = Mat("Jatayu_Plumage", new Color(.8f, .66f, .43f));
            var copper = MaterialAt("Jatayu_Copper"); if (copper == null) copper = Mat("Jatayu_Copper", new Color(.68f,.31f,.12f));
            var teal = MaterialAt("Jatayu_Teal"); if (teal == null) teal = Mat("Jatayu_Teal", new Color(.075f,.24f,.27f));
            ctrl.deer = Deer(gold, cream, out var legs); ctrl.legs = legs;
            // Spawn behind Panchavati's hut and send the deer along the north trail.
            ctrl.deer.position = new Vector3(3.5f, .1f, 19.5f);
            ctrl.deerHealth = ctrl.deer.gameObject.AddComponent<Health>();
            var hs = new SerializedObject(ctrl.deerHealth); hs.FindProperty("_maximumHealth").floatValue = 1; hs.ApplyModifiedPropertiesWithoutUndo();
            var hit = ctrl.deer.gameObject.AddComponent<BoxCollider>(); hit.center = new Vector3(0, 1, 0); hit.size = new Vector3(1.1f, 1.8f, 2.3f);
            InstallMarichaDeerModel(ctrl, true);
            var points = new[] { new Vector3(3.5f, .1f, 24f), new Vector3(4.5f, .1f, 28f), new Vector3(5.5f, .1f, 32f) };
            ctrl.route = points.Select((p, i) => { var t = new GameObject("DeerWaypoint_" + i).transform; t.SetParent(ctrl.transform); t.position = p; return t; }).ToArray();
            ctrl.jatayu = Bird(dark, cream, gold); ctrl.jatayu.position = new Vector3(-9, .1f, -35);
            InstallJatayuModel(ctrl.jatayu, false);
            Dialogue(sita.gameObject, Ids[0], "Speak with Sita", "Sita", new[] { "Rama, look at that wondrous deer beside the trees. Its coat shines like gold and jewels.", "If it can be approached safely, bring it closer. Lakshmana will remain with me." });
            var zone = new GameObject("Return_To_Hermitage"); zone.transform.position = new Vector3(0, 1, 7); var box = zone.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(10, 4, 9); var z = zone.AddComponent<ObjectiveZoneTrigger>(); Set(z, "_questManagerComponent", qm); var zs = new SerializedObject(z); zs.FindProperty("_objectiveId").intValue = (int)Ids[3]; zs.ApplyModifiedPropertiesWithoutUndo();
            var clue = new GameObject("Scattered_Ornaments"); clue.transform.position = new Vector3(1, .1f, -12);
            for (int i = 0; i < 5; i++) Part(clue.transform, "Ornament", new Vector3(i * .19f, .1f, Mathf.Sin(i) * .25f), new Vector3(.14f, .07f, .14f), gold);
            Dialogue(clue, Ids[4], "Inspect scattered ornaments", "Rama", new[] { "These ornaments are Sita's. The earth is scarred by a struggle.", "Broken feathers lie farther south. Someone tried to stop her captor." });
            Dialogue(ctrl.jatayu.gameObject, Ids[5], "Speak with Jatayu", "Jatayu", new[] { "Rama... Ravana seized Sita. I challenged him in the sky, but he struck down my wings.", "He carried her south. She called your name and resisted him. Follow that path, son of Dasharatha.", "Rama kneels beside the faithful protector. With gratitude and sorrow, he honours Jatayu and vows to find Sita." });
            BuildCaption(ctrl);
            PolishCharacters();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            var builds = EditorBuildSettings.scenes.ToList(); if (!builds.Any(s => s.path == ScenePath)) builds.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = builds.ToArray();
            AssetDatabase.SaveAssets(); Debug.Log("Chapter 6 built with six sequential objectives.");
        }

        [MenuItem("Project Ayodhya/Install Chapter 6 Sage Ravana Disguise")]
        public static void InstallSageRavanaDisguise()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Exit Play Mode first.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var ctrl = Object.FindAnyObjectByType<Chapter6DeceptionController>();
            if (ctrl == null) throw new System.InvalidOperationException("Chapter6DeceptionController not found in Chapter 6.");

            if (ctrl.ravanaSage == null)
            {
                var existing = GameObject.Find("Ravana_SageDisguise_Chapter6");
                ctrl.ravanaSage = existing != null ? existing.transform : CreateSageDisguiseActor();
            }

            ctrl.sageWalkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/Characters/Rama/Animations/Rama_Walk.anim");
            EditorUtility.SetDirty(ctrl);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Project Ayodhya] Installed Sage Ravana disguise in Chapter 6.");
        }

        private static Transform CreateSageDisguiseActor()
        {
            var sage = Actor("Ravana_SageDisguise_Chapter6", "Assets/Prefabs/Characters/SageVishvamitra_Character.prefab", new Vector3(0f, 0f, 15.2f));
            foreach (var b in sage.GetComponentsInChildren<MonoBehaviour>(true)) b.enabled = false;
            foreach (var c in sage.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            sage.gameObject.SetActive(false);
            return sage;
        }

        [MenuItem("Project Ayodhya/Install Pushpak Vimana in Chapter 6")]
        public static void InstallPushpakaVimana()
        {
            if (Application.isPlaying) { Debug.LogError("Exit Play Mode before installing the Pushpak Vimana."); return; }
            var controller = Object.FindAnyObjectByType<Chapter6DeceptionController>();
            if (controller == null || controller.gameObject.scene.path != ScenePath)
            {
                Debug.LogError("Open Chapter6_GoldenDeception before installing the Pushpak Vimana.");
                return;
            }
            InstallPushpakaVimana(controller, controller.gameObject.scene);
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
            EditorSceneManager.SaveScene(controller.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Installed the optimized Pushpak Vimana and assigned its passenger seat anchors.");
        }

        static void InstallPushpakaVimana(Chapter6DeceptionController controller, UnityEngine.SceneManagement.Scene scene)
        {
            const string modelPath = Folder + "/PushpakaVimana_Mobile.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null) throw new System.InvalidOperationException("Could not load " + modelPath + ". Reimport the Blender FBX first.");

            Transform ship = controller.pushpakVimana;
            if (ship == null)
            {
                var existing = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Pushpak_Vimana");
                ship = existing;
            }
            if (ship == null)
            {
                var instance = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
                if (instance == null) throw new System.InvalidOperationException("Unity could not instantiate the Pushpak Vimana FBX.");
                instance.name = "Pushpak_Vimana";
                instance.transform.SetParent(controller.transform, true);
                ship = instance.transform;
            }
            controller.pushpakVimana = ship;
            ship.gameObject.SetActive(false);
            EditorUtility.SetDirty(controller);
        }

        [MenuItem("Project Ayodhya/Install Blender Maricha Deer Model")]
        public static void InstallMarichaDeerModel()
        {
            if (Application.isPlaying) { Debug.LogError("Exit Play Mode before installing the deer model."); return; }
            var controller = Object.FindAnyObjectByType<Chapter6DeceptionController>();
            if (controller == null || controller.gameObject.scene.path != ScenePath || controller.deer == null)
            {
                Debug.LogError("Open Chapter6_GoldenDeception before installing the Blender deer model.");
                return;
            }
            InstallMarichaDeerModel(controller, true);
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
            EditorSceneManager.SaveScene(controller.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Installed Maricha's Blender deer visual and preserved its chase, health, hitbox, and leg animation hooks.");
        }

        static void InstallMarichaDeerModel(Chapter6DeceptionController controller, bool savePrefab)
        {
            const string modelPath = Folder + "/MarichaGoldenDeer_Mobile.fbx";
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null) throw new System.InvalidOperationException("Could not load " + modelPath + ". Reimport the Blender FBX first.");

            var deer = controller.deer;
            for (int i = deer.childCount - 1; i >= 0; i--) Object.DestroyImmediate(deer.GetChild(i).gameObject);
            var model = PrefabUtility.InstantiatePrefab(modelAsset, deer.gameObject.scene) as GameObject;
            if (model == null) throw new System.InvalidOperationException("Unity could not instantiate the Maricha deer FBX.");
            model.name = "Maricha_GoldenDeer_Model";
            Quaternion importedAxisCorrection = model.transform.localRotation;
            model.transform.SetParent(deer, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.AngleAxis(180f, Vector3.up) * importedAxisCorrection;
            model.transform.localScale = Vector3.one;
            ApplyMarichaMaterials(model);

            var names = new[] { "FrontLeft", "FrontRight", "BackLeft", "BackRight" };
            var legs = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string prefix = "Leg_" + names[i];
                legs[i] = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith(prefix));
                if (legs[i] == null) throw new System.InvalidOperationException("The deer FBX is missing the " + prefix + " animation pivot.");
            }
            controller.legs = legs;
            var hitbox = deer.GetComponent<BoxCollider>();
            if (hitbox != null)
            {
                hitbox.center = new Vector3(0f, 1f, .13f);
                hitbox.size = new Vector3(1.1f, 1.8f, 2.3f);
            }
            if (savePrefab) PrefabUtility.SaveAsPrefabAsset(deer.gameObject, Folder + "/Maricha_GoldenDeer.prefab");
            EditorUtility.SetDirty(controller);
        }

        static void ApplyMarichaMaterials(GameObject model)
        {
            var body = DeerMaterial("Maricha_Deer_BronzeHide", new Color(.48f, .24f, .105f), .04f, .32f);
            var undercoat = DeerMaterial("Maricha_Deer_Undercoat", new Color(.52f, .28f, .12f), .08f, .42f);
            var gold = DeerMaterial("Maricha_Deer_Glow", new Color(.48f, .24f, .105f), .04f, .32f);
            var antler = DeerMaterial("Maricha_Deer_Antler", new Color(.19f, .075f, .027f), .35f, .32f);
            var goldTip = DeerMaterial("Maricha_Deer_AntlerTip", new Color(.95f, .52f, .07f), .48f, .22f, new Color(1f, .32f, .02f) * .8f);
            var hoof = DeerMaterial("Maricha_Deer_Hoof", new Color(.055f, .026f, .014f), .16f, .28f);
            var eye = DeerMaterial("Maricha_Deer_Eye", new Color(1f, .29f, .018f), .2f, .17f, new Color(1f, .16f, .005f) * 2.4f);
            var muzzle = DeerMaterial("Maricha_Deer_Muzzle", new Color(.62f, .39f, .24f), .04f, .5f);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var source = renderer.sharedMaterials;
                for (int i = 0; i < source.Length; i++)
                {
                    string n = source[i] == null ? string.Empty : source[i].name.ToLowerInvariant();
                    if (n.Contains("dark bronze hide")) source[i] = body;
                    else if (n.Contains("warm russet undercoat")) source[i] = undercoat;
                    else if (n.Contains("luminous gold markings")) source[i] = gold;
                    else if (n.Contains("dark amber antler")) source[i] = antler;
                    else if (n.Contains("gilded antler tips")) source[i] = goldTip;
                    else if (n.Contains("polished dark hoof")) source[i] = hoof;
                    else if (n.Contains("amber eyes")) source[i] = eye;
                    else if (n.Contains("pale muzzle")) source[i] = muzzle;
                }
                renderer.sharedMaterials = source;
            }
        }

        [MenuItem("Project Ayodhya/Install Blender Jatayu Model")]
        public static void InstallBlenderJatayuModel()
        {
            if (Application.isPlaying) { Debug.LogError("Exit Play Mode before installing the Blender Jatayu model."); return; }
            var controller = Object.FindAnyObjectByType<Chapter6DeceptionController>();
            if (controller == null || controller.gameObject.scene.path != ScenePath || controller.jatayu == null)
            {
                Debug.LogError("Open Chapter6_GoldenDeception before installing the Blender Jatayu model.");
                return;
            }
            InstallJatayuModel(controller.jatayu, true);
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
            EditorSceneManager.SaveScene(controller.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Installed the Blender Jatayu eagle while preserving its Chapter 6 dialogue and interaction trigger.");
        }

        static void InstallJatayuModel(Transform root, bool savePrefab)
        {
            const string modelPath = Folder + "/JatayuEagle_Mobile.fbx";
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null) throw new System.InvalidOperationException("Could not load " + modelPath + ". Reimport the Blender FBX first.");

            for (int i = root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.GetChild(i).gameObject);
            var model = PrefabUtility.InstantiatePrefab(modelAsset, root.gameObject.scene) as GameObject;
            if (model == null) throw new System.InvalidOperationException("Unity could not instantiate the Jatayu FBX.");
            model.name = "Jatayu_Eagle_Model";
            Quaternion importedAxisCorrection = model.transform.localRotation;
            model.transform.SetParent(root, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.AngleAxis(180f, Vector3.up) * importedAxisCorrection;
            model.transform.localScale = Vector3.one;
            ApplyJatayuMaterials(model);
            if (savePrefab) PrefabUtility.SaveAsPrefabAsset(root.gameObject, Folder + "/Jatayu_WoundedProtector.prefab");
            EditorUtility.SetDirty(root);
        }

        static void ApplyJatayuMaterials(GameObject model)
        {
            var body = JatayuMaterial("Jatayu_Eagle_Body", new Color(.27f, .125f, .055f), .02f, .34f);
            var cover = JatayuMaterial("Jatayu_Eagle_Covert", new Color(.47f, .22f, .09f), .03f, .38f);
            var tawny = JatayuMaterial("Jatayu_Eagle_Tawny", new Color(.61f, .37f, .17f), .02f, .43f);
            var flight = JatayuMaterial("Jatayu_Eagle_Flight", new Color(.085f, .065f, .052f), .02f, .28f);
            var flightWarm = JatayuMaterial("Jatayu_Eagle_FlightWarm", new Color(.20f, .105f, .052f), .02f, .34f);
            var beak = JatayuMaterial("Jatayu_Eagle_Beak", new Color(.075f, .052f, .035f), .03f, .38f);
            var cere = JatayuMaterial("Jatayu_Eagle_Cere", new Color(.68f, .39f, .12f), .02f, .38f);
            var talon = JatayuMaterial("Jatayu_Eagle_Talon", new Color(.035f, .025f, .019f), .02f, .3f);
            var eye = JatayuMaterial("Jatayu_Eagle_Eye", new Color(.96f, .38f, .025f), .04f, .2f);
            var eyeRim = JatayuMaterial("Jatayu_Eagle_EyeRim", new Color(.075f, .04f, .02f), .02f, .38f);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string sourceName = slots[i] == null ? string.Empty : slots[i].name.ToLowerInvariant();
                    if (sourceName.Contains("warm umber body")) slots[i] = body;
                    else if (sourceName.Contains("russet shoulder coverts")) slots[i] = cover;
                    else if (sourceName.Contains("tawny head and mantle")) slots[i] = tawny;
                    else if (sourceName.Contains("dark flight feathers")) slots[i] = flight;
                    else if (sourceName.Contains("warm flight feather edges")) slots[i] = flightWarm;
                    else if (sourceName.Contains("charcoal horn")) slots[i] = beak;
                    else if (sourceName.Contains("ochre cere and scaled legs")) slots[i] = cere;
                    else if (sourceName.Contains("dark horn talons")) slots[i] = talon;
                    else if (sourceName.Contains("amber eyes")) slots[i] = eye;
                    else if (sourceName.Contains("dark eye rims")) slots[i] = eyeRim;
                }
                renderer.sharedMaterials = slots;
            }
        }

        static Material JatayuMaterial(string name, Color color, float metallic, float smoothness)
        {
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            material.enableInstancing = true;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_EmissionColor"))
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material DeerMaterial(string name, Color color, float metallic, float smoothness, Color? emission = null)
        {
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            material.enableInstancing = true;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_EmissionColor"))
            {
                if (emission.HasValue)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", emission.Value);
                }
                else
                {
                    material.DisableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", Color.black);
                }
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        [MenuItem("Project Ayodhya/Polish Chapter 6 Characters")]
        public static void PolishCharacters()
        {
            var c = Object.FindAnyObjectByType<Chapter6DeceptionController>();
            if (c == null || Application.isPlaying) return;
            bool hasBlenderDeer = c.deer.Find("Maricha_GoldenDeer_Model") != null;
            var gold = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Maricha_Gold.mat");
            var cream = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Jatayu_Plumage.mat");
            var dark = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Jatayu_Feathers.mat");
            gold.SetFloat("_Metallic", .55f); gold.SetFloat("_Smoothness", .6f);
            gold.EnableKeyword("_EMISSION"); gold.SetColor("_EmissionColor", new Color(.22f,.11f,.015f));
            EditorUtility.SetDirty(gold);
            if (!hasBlenderDeer && c.deer.Find("Eye_L") == null)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Part(c.deer, side < 0 ? "Eye_L" : "Eye_R", new Vector3(side * .175f, 2.05f, .99f), Vector3.one * .075f, dark);
                    for (int i = 0; i < 12; i++) Part(c.deer, "IvorySpot", new Vector3(side * .305f, 1.23f + (i % 2) * .16f, -.48f + (i / 2) * .17f), new Vector3(.035f, .065f, .07f), cream);
                }
                Part(c.deer, "Nose", new Vector3(0, 1.96f, 1.16f), new Vector3(.2f, .14f, .13f), dark);
                Bone(c.deer, "Tail", new Vector3(0, 1.4f, -.6f), new Vector3(0, 1.3f, -1), .16f, cream);
                foreach (var leg in c.legs) Part(leg, "Hoof", new Vector3(0, -1, 0), new Vector3(.13f, .14f, .22f), dark);
            }
            bool hasBlenderJatayu = c.jatayu.Find("Jatayu_Eagle_Model") != null;
            if (!hasBlenderJatayu)
                foreach (int side in new[] { -1, 1 })
                {
                    string eyeName = side < 0 ? "Eye_L" : "Eye_R";
                    if (c.jatayu.Find(eyeName) == null) Part(c.jatayu, eyeName, new Vector3(side * .24f, 1.2f, 1.03f), Vector3.one * .08f, dark);
                }
            PrefabUtility.SaveAsPrefabAsset(c.deer.gameObject,Folder+"/Maricha_GoldenDeer.prefab");
            PrefabUtility.SaveAsPrefabAsset(c.jatayu.gameObject,Folder+"/Jatayu_WoundedProtector.prefab");
            EditorSceneManager.MarkSceneDirty(c.gameObject.scene);EditorSceneManager.SaveScene(c.gameObject.scene);AssetDatabase.SaveAssets();
        }
        static Transform Actor(string name, string path, Vector3 position)
        { var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)); go.name = name; go.transform.position = position; return go.transform; }
        static Material Mat(string name, Color color)
        { var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.color = color; mat.enableInstancing = true; AssetDatabase.CreateAsset(mat, Folder + "/" + name + ".mat"); return mat; }
        static Transform Part(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = mat; Object.DestroyImmediate(g.GetComponent<Collider>()); return g.transform; }
        static void Bone(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material mat)
        { var p = Part(parent, name, (a + b) * .5f, new Vector3(radius, Vector3.Distance(a,b), radius), mat); p.up = (b-a).normalized; }
        static Transform Deer(Material gold, Material cream, out Transform[] legs)
        {
            var root = new GameObject("Maricha_GoldenDeer").transform;
            Part(root, "Body", new Vector3(0,1.15f,0), new Vector3(.65f,.85f,1.5f),gold);
            Part(root, "Chest", new Vector3(0,1.2f,.5f), new Vector3(.55f,.85f,.65f),cream);
            Bone(root,"Neck",new Vector3(0,1.3f,.5f),new Vector3(0,1.95f,.8f),.36f,gold);
            Part(root,"Head",new Vector3(0,2,.87f),new Vector3(.38f,.42f,.65f),gold);
            legs = new Transform[4];
            for(int i=0;i<4;i++) { float x=i<2?-.24f:.24f; float z=i%2==0?-.48f:.48f; var l=new GameObject("Leg_"+i).transform;l.SetParent(root,false);l.localPosition=new Vector3(x,1.1f,z);Bone(l,"Upper",Vector3.zero,new Vector3(0,-.55f,.08f),.14f,gold);Bone(l,"Lower",new Vector3(0,-.55f,.08f),new Vector3(0,-1,0),.09f,cream);legs[i]=l; }
            for(int side=-1;side<=1;side+=2) {Part(root,"Ear",new Vector3(side*.28f,2.12f,.72f),new Vector3(.36f,.12f,.17f),gold); for(int i=0;i<3;i++) {Vector3 a=new Vector3(side*(.12f+i*.12f),2.15f+i*.22f,.7f);Vector3 b=a+new Vector3(side*.12f,.28f,-.1f);Bone(root,"Antler",a,b,.055f,cream);Bone(root,"Tine",b,b+new Vector3(side*.17f,.16f,.17f),.04f,cream);} }
            return root;
        }
        static Transform Bird(Material dark,Material cream,Material gold)
        {
            var root=new GameObject("Jatayu_WoundedProtector").transform;
            BuildBirdModel(root,dark,cream,gold,MaterialAt("Jatayu_Copper"),MaterialAt("Jatayu_Teal"));
            return root;
        }
        static Material MaterialAt(string name) => AssetDatabase.LoadAssetAtPath<Material>(Folder+"/"+name+".mat");

        [MenuItem("Project Ayodhya/Rebuild Jatayu Model")]
        public static void RebuildJatayu()
        {
            if(Application.isPlaying) return;
            var c=Object.FindAnyObjectByType<Chapter6DeceptionController>();
            if(c==null||c.jatayu==null) { Debug.LogError("Open Chapter6_GoldenDeception before rebuilding Jatayu."); return; }
            InstallJatayuModel(c.jatayu, true);
            EditorSceneManager.MarkSceneDirty(c.gameObject.scene);EditorSceneManager.SaveScene(c.gameObject.scene);AssetDatabase.SaveAssets();
            Debug.Log("Installed the Blender Jatayu eagle with spread layered wings and a hooked beak.");
        }

        sealed class FeatherMeshBuilder
        {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector3> normals=new List<Vector3>();
            readonly List<int>[] triangles={new List<int>(),new List<int>(),new List<int>()};
            public void Feather(Vector3 basePoint,Vector3 direction,float length,float width,Vector3 sideAxis,int material)
            {
                direction.Normalize(); sideAxis=Vector3.ProjectOnPlane(sideAxis,direction).normalized;
                if(sideAxis.sqrMagnitude<.1f) sideAxis=Vector3.Cross(direction,Vector3.forward).normalized;
                Vector3 normal=Vector3.Cross(direction,sideAxis).normalized; Vector3 lift=normal*.055f;
                float[] t={0,.22f,.53f,.82f,1}; float[] w={.02f,.38f,.50f,.32f,0}; int start=vertices.Count;
                for(int i=0;i<t.Length;i++)
                {
                    Vector3 p=basePoint+direction*(length*t[i])+Vector3.up*(Mathf.Sin(t[i]*Mathf.PI)*.035f);
                    vertices.Add(p-sideAxis*width*w[i]); vertices.Add(p+lift); vertices.Add(p+sideAxis*width*w[i]);
                }
                Vector3 n=normal; for(int i=0;i<t.Length*3;i++) normals.Add(n);
                for(int i=0;i<t.Length-1;i++)
                {
                    int q=start+i*3,r=q+3; Quad(triangles[material],q,r,q+1,r+1);Quad(triangles[material],q+1,r+1,q+2,r+2);
                }
            }
            static void Quad(List<int> list,int a,int b,int c,int d){list.Add(a);list.Add(b);list.Add(c);list.Add(c);list.Add(b);list.Add(d);}
            public Mesh Finish(string name)
            {
                var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32}; mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.subMeshCount=3;
                for(int i=0;i<3;i++)mesh.SetTriangles(triangles[i],i); mesh.RecalculateBounds();return mesh;
            }
        }
        static void BuildBirdModel(Transform root,Material dark,Material cream,Material gold,Material copper,Material teal)
        {
            Part(root,"DeepChest",new Vector3(0,1.45f,.25f),new Vector3(1.62f,1.48f,1.8f),dark);
            Part(root,"Breast",new Vector3(0,1.45f,.89f),new Vector3(1.18f,1.35f,.72f),copper);
            Part(root,"ShoulderMantle",new Vector3(0,1.93f,-.17f),new Vector3(1.68f,1.05f,1.18f),dark);
            Bone(root,"SwanlikeNeck",new Vector3(0,1.75f,.82f),new Vector3(0,2.55f,1.06f),.49f,copper);
            Part(root,"GoldenEagleCrown",new Vector3(0,2.62f,1.12f),new Vector3(.94f,.90f,1.02f),cream);
            Part(root,"Cere",new Vector3(0,2.43f,1.57f),new Vector3(.42f,.30f,.28f),gold);
            Bone(root,"StrongUpperBeak",new Vector3(0,2.37f,1.63f),new Vector3(0,2.34f,2.02f),.18f,gold);
            Bone(root,"RaptorHook",new Vector3(0,2.36f,2.01f),new Vector3(0,2.10f,1.94f),.115f,dark);
            Bone(root,"LowerMandible",new Vector3(0,2.18f,1.66f),new Vector3(0,2.11f,1.91f),.095f,cream);
            for(int side=-1;side<=1;side+=2)
            {
                Part(root,"AmberEyeRidge",new Vector3(side*.275f,2.68f,1.4f),new Vector3(.27f,.22f,.22f),gold);
                Part(root,"LuminousAmberEye",new Vector3(side*.27f,2.64f,1.565f),new Vector3(.135f,.14f,.085f),cream);
                Part(root,"DarkPupil",new Vector3(side*.27f,2.635f,1.635f),new Vector3(.06f,.075f,.035f),dark);
            }
            // Twin strands of gold beads honour Jatayu as a divine king of birds.
            for(int strand=0;strand<2;strand++) for(int i=0;i<18;i++)
            {
                float a=i*Mathf.PI*2f/18f;float ry=.37f+strand*.07f;float rz=.39f+strand*.065f;
                Part(root,"NecklaceGoldBead",new Vector3(Mathf.Cos(a)*ry,2.24f-strand*.10f+Mathf.Sin(a)*.10f,1.0f+Mathf.Sin(a)*rz),new Vector3(.085f,.09f,.085f),gold);
            }
            var feathers=new FeatherMeshBuilder();
            // Ten metre wings with long swept primaries and overlapping copper, amber and teal coverts.
            for(int side=-1;side<=1;side+=2)
            {
                int si=side<0?0:1;
                for(int i=0;i<19;i++)
                {
                    float u=i/18f;float x=.55f+u*3.35f;float y=2.02f+Mathf.Sin(u*Mathf.PI)*.72f;float len=2.05f+.30f*Mathf.Sin(u*Mathf.PI*.8f);
                    Vector3 start=new Vector3(side*x,y,.03f-u*.25f);
                    Vector3 dir=new Vector3(side*(.20f+.34f*u),-.91f,-.20f);
                    feathers.Feather(start,dir,len,.31f,Vector3.up*side,(i%5==0)?2:(i%3==0?0:1));
                    Vector3 secondary=new Vector3(side*x,y-.05f,-.02f);
                    feathers.Feather(secondary,new Vector3(side*(.12f+.20f*u),-.95f,-.14f),1.4f,.27f,Vector3.up*side,i%4==0?2:1);
                }
                for(int row=0;row<4;row++) for(int i=0;i<17-row*2;i++)
                {
                    float u=i/(float)(16-row*2); float x=.6f+u*2.9f;
                    float z=.32f-row*.22f; float y=2.12f+Mathf.Sin(u*Mathf.PI)*.62f-row*.09f;
                    int m=row==0?(i%4==0?2:1):(i%5==0?0:(i%4==0?2:1));
                    feathers.Feather(new Vector3(side*x,y,z),new Vector3(side*(.82f+.16f*u),-.08f,-.18f),.62f+row*.04f,.32f,Vector3.up,m);
                }
                // Layered mantle and throat feathers catch the light above the larger forms.
                for(int row=0;row<5;row++) for(int i=0;i<7-row/2;i++)
                {
                    float x=(i-(6-row/2)*.5f)*.19f;float y=1.95f-row*.19f;float z=1.53f-row*.035f;
                    feathers.Feather(new Vector3(x,y,z),new Vector3(x*.14f,-.55f,.84f),.52f,.17f,Vector3.right,row%2==0?0:2);
                }
                // Six long tail streamers fan behind Jatayu's fallen body.
                for(int i=0;i<6;i++)
                {
                    float u=(i-2.5f)/2.5f;
                    feathers.Feather(new Vector3(side*u*.28f,1.1f,-.48f),new Vector3(u*.28f,-.08f,-1f),2.6f-Mathf.Abs(u)*.2f,.23f,Vector3.up,i%3==0?2:0);
                }
                // Powerful scaly legs and three curved talons per foot.
                float fx=side*.48f;
                Bone(root,"GoldScaledTarsus",new Vector3(fx,1.05f,.48f),new Vector3(fx,.24f,.77f),.18f,gold);
                Part(root,"BroadFootPad",new Vector3(fx,.2f,.88f),new Vector3(.4f,.2f,.42f),gold);
                for(int toe=0;toe<3;toe++)
                {
                    float tx=fx+(toe-1)*.19f;Vector3 a=new Vector3(tx,.18f,.92f);Vector3 b=new Vector3(tx+(toe-1)*.12f,.1f,1.39f-Mathf.Abs(toe-1)*.1f);
                    Bone(root,"TalonedToe",a,b,.1f,cream);Bone(root,"BlackTalon",b,b+new Vector3((toe-1)*.045f,-.27f,-.12f),.065f,dark);
                }
                Bone(root,"RearTalon",new Vector3(fx,.2f,.65f),new Vector3(fx,.02f,.32f),.08f,cream);
                Bone(root,"WingArm",new Vector3(side*.28f,1.9f,-.05f),new Vector3(side*2.65f,2.72f,-.05f),.18f,teal);
            }
            for(int i=0;i<9;i++)
                feathers.Feather(new Vector3((i-4)*.12f,2.83f,1.0f),new Vector3((i-4)*.07f,.58f,-.32f),.72f,.16f,Vector3.right,i%3==0?2:1);
            Mesh mesh=feathers.Finish("Jatayu_LayeredEaglePlumage");
            string meshPath=Folder+"/Jatayu_LayeredEaglePlumage.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);if(existing!=null)AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh,meshPath);
            var plumage=new GameObject("SpreadWings_FeatherFan");plumage.transform.SetParent(root,false);
            var filter=plumage.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
            var renderer=plumage.AddComponent<MeshRenderer>();renderer.sharedMaterials=new[]{copper,teal,cream};
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;renderer.receiveShadows=true;
            CombineBirdParts(root);
        }
        static void CombineBirdParts(Transform root)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            var filters=root.GetComponentsInChildren<MeshFilter>(true);
            foreach(var filter in filters)
            {
                if(filter == plumageFilter(root)) continue;
                var renderer=filter.GetComponent<MeshRenderer>();
                if(renderer==null||filter.sharedMesh==null||renderer.sharedMaterial==null) continue;
                var material=renderer.sharedMaterial;
                if(!groups.TryGetValue(material,out var entries)){entries=new List<CombineInstance>();groups.Add(material,entries);}
                entries.Add(new CombineInstance{mesh=filter.sharedMesh,transform=root.worldToLocalMatrix*filter.transform.localToWorldMatrix});
            }
            foreach(var pair in groups)
            {
                var combined=new Mesh{name="JatayuBody_"+pair.Key.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                combined.CombineMeshes(pair.Value.ToArray(),true,true);combined.RecalculateBounds();combined.RecalculateNormals();
                string safeName=pair.Key.name.Replace(" ","_");string assetPath=Folder+"/JatayuBody_"+safeName+".asset";
                var old=AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);if(old!=null)AssetDatabase.DeleteAsset(assetPath);
                AssetDatabase.CreateAsset(combined,assetPath);
                var go=new GameObject("Combined_"+safeName);go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh=combined;
                var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=pair.Key;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;mr.receiveShadows=true;
            }
            foreach(var filter in filters)
                if(filter!=null&&filter.gameObject!=root.gameObject&&filter.transform!=plumageFilter(root).transform)
                    Object.DestroyImmediate(filter.gameObject);
        }
        static MeshFilter plumageFilter(Transform root) => root.Find("SpreadWings_FeatherFan").GetComponent<MeshFilter>();
        static void Dialogue(GameObject go, QuestObjectiveId id,string prompt,string speaker,string[] lines)
        {
            var d=go.AddComponent<DialogueSequenceInteractable>();var s=new SerializedObject(d);
            s.FindProperty("_objectiveId").intValue=(int)id;s.FindProperty("_availability").intValue=1;s.FindProperty("_autoCompleteObjectiveOnInteract").boolValue=false;s.FindProperty("_completeObjectiveWhenFinished").boolValue=true;
            Str(s,"_interactionPrompt",prompt);Str(s,"_speakerName",speaker);var a=s.FindProperty("_dialogueLines");a.arraySize=lines.Length;for(int i=0;i<lines.Length;i++)a.GetArrayElementAtIndex(i).stringValue=lines[i];s.ApplyModifiedPropertiesWithoutUndo();
            var c=go.AddComponent<SphereCollider>();c.isTrigger=true;c.radius=2;
        }
        static void BuildCaption(Chapter6DeceptionController ctrl)
        {
            var g=new GameObject("Chapter6_CinematicCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));var canvas=g.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=150;
            var scaler=g.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var panel=new GameObject("CaptionPanel",typeof(RectTransform),typeof(Image));panel.transform.SetParent(g.transform,false);var r=panel.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=new Vector2(1,.23f);r.offsetMin=r.offsetMax=Vector2.zero;panel.GetComponent<Image>().color=new Color(.025f,.02f,.015f,.92f);
            var text=new GameObject("Caption",typeof(RectTransform),typeof(TextMeshProUGUI));text.transform.SetParent(panel.transform,false);var tr=text.GetComponent<RectTransform>();tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=new Vector2(100,20);tr.offsetMax=new Vector2(-100,-20);var tmp=text.GetComponent<TextMeshProUGUI>();tmp.fontSize=30;tmp.color=new Color(1,.86f,.59f);tmp.alignment=TextAlignmentOptions.Center;tmp.enableAutoSizing=true;tmp.fontSizeMin=18;tmp.fontSizeMax=30;
            ctrl.captionPanel=g.GetComponent<CanvasGroup>();ctrl.caption=tmp;
        }
    }
}
